/**
 * 微信游戏圈数据解密：客户端调用 wx.getGameClubData 一次拉取
 *   type 1: 加入游戏圈时间（秒级时间戳，>0 即已入圈）
 *   type 4: 当天(自然日)点赞帖子数
 *   type 5: 当天(自然日)评论帖子数
 *   type 6: 当天(自然日)发表帖子数
 * 用登录时存下的 session_key 解密后返回给客户端，累计与领奖随存档结算，并记录最近一次同步诊断快照。
 *
 * 集合：cunkou_wxSessions（userId 唯一索引）
 */

const crypto = require('crypto');
const { httpError } = require('./http');
const { getApp } = require('./db');
const { getCollectionName } = require('./config');

const TYPE_JOIN_TIME = 1;
const TYPE_DAY_LIKES = 4;
const TYPE_DAY_COMMENTS = 5;
const TYPE_DAY_POSTS = 6;

function isCollectionNotExistError(error) {
  const msg = String((error && error.message) || (error && error.code) || error || '');
  return /collection not exist|DATABASE_COLLECTION_NOT_EXIST|ResourceNotFound|Db or Table not exist|-502005/i.test(msg);
}

function getSessionCollectionName() {
  return getCollectionName('wxSessions', 'wx');
}

function getSessionCollection() {
  return getApp().database().collection(getSessionCollectionName());
}

async function ensureSessionCollection() {
  const db = getApp().database();
  if (typeof db.createCollection === 'function') {
    try {
      await db.createCollection(getSessionCollectionName());
    } catch (_) {}
  }
}

async function upsertWxSession(userId, sessionKey) {
  if (!sessionKey) return;
  const col = getSessionCollection();
  const now = Date.now();
  let res;
  try {
    res = await col.where({ userId }).limit(1).get();
  } catch (error) {
    if (!isCollectionNotExistError(error)) throw error;
    await ensureSessionCollection();
    res = await col.where({ userId }).limit(1).get();
  }
  const existing = (res && Array.isArray(res.data) && res.data[0]) || null;
  if (existing && existing._id) {
    await col.doc(existing._id).update({ sessionKey, updatedAt: now });
    return;
  }
  await col.add({ userId, sessionKey, updatedAt: now });
}

async function readWxSessionDoc(userId) {
  let res;
  try {
    res = await getSessionCollection().where({ userId }).limit(1).get();
  } catch (error) {
    if (isCollectionNotExistError(error)) {
      await ensureSessionCollection();
      return null;
    }
    throw error;
  }
  return (res && Array.isArray(res.data) && res.data[0]) || null;
}

async function recordSyncDiag(docId, diag) {
  if (!docId || !diag) return;
  try {
    await getSessionCollection().doc(docId).update(diag);
  } catch (_) {}
}

function decrypt(sessionKey, encryptedData, iv) {
  const keyBuf = Buffer.from(sessionKey, 'base64');
  const ivBuf = Buffer.from(iv, 'base64');
  const cipherBuf = Buffer.from(encryptedData, 'base64');
  if (keyBuf.length !== 16 || ivBuf.length !== 16 || cipherBuf.length === 0) {
    throw httpError(400, 'DECRYPT_FAIL', 'session_key 或 iv 长度异常');
  }
  try {
    const decipher = crypto.createDecipheriv('aes-128-cbc', keyBuf, ivBuf);
    decipher.setAutoPadding(true);
    const text = Buffer.concat([
      decipher.update(cipherBuf),
      decipher.final(),
    ]).toString('utf8');
    return JSON.parse(text);
  } catch (error) {
    throw httpError(400, 'DECRYPT_FAIL', (error && error.message) || '游戏圈数据解密失败');
  }
}

function typeOf(entry) {
  if (!entry) return 0;
  const t = entry.dataType;
  if (typeof t === 'number') return t;
  if (typeof t === 'string') return Number(t) || 0;
  if (t && typeof t === 'object' && t.type !== undefined) return Number(t.type) || 0;
  return Number(entry.type || 0);
}

function intVal(list, targetType) {
  let best = 0;
  for (const entry of list) {
    if (typeOf(entry) !== targetType) continue;
    const n = Number(entry && entry.value);
    if (Number.isFinite(n) && n > best) best = Math.floor(n);
  }
  return best;
}

async function handleGameClubSync(req) {
  const { requireUser } = require('./auth');
  const { userId, platform } = requireUser(req);
  if (platform !== 'wx') throw httpError(400, 'NOT_WX', '游戏圈只在微信里可用');
  const body = req.body || {};
  const encryptedData = String(body.encryptedData || '').trim();
  const iv = String(body.iv || '').trim();
  if (!encryptedData || !iv) throw httpError(400, 'BAD_GAME_CLUB_PAYLOAD', 'encryptedData / iv 缺失');
  const sessionDoc = await readWxSessionDoc(userId);
  const sessionKey = sessionDoc && typeof sessionDoc.sessionKey === 'string' ? sessionDoc.sessionKey : '';
  if (!sessionKey) throw httpError(400, 'NO_WX_SESSION', '微信 session 未就绪，请重新登录');
  let data;
  try {
    data = decrypt(sessionKey, encryptedData, iv);
  } catch (error) {
    await recordSyncDiag(sessionDoc && sessionDoc._id, {
      lastClubSyncAt: Date.now(),
      lastClubSyncOk: false,
      lastClubSyncErr: String((error && error.code) || (error && error.message) || 'DECRYPT_FAIL'),
    });
    throw error;
  }
  const list = Array.isArray(data && data.dataList) ? data.dataList : [];
  const joinTime = intVal(list, TYPE_JOIN_TIME);
  const dayLikes = intVal(list, TYPE_DAY_LIKES);
  const dayComments = intVal(list, TYPE_DAY_COMMENTS);
  const dayPosts = intVal(list, TYPE_DAY_POSTS);
  const joined = joinTime > 0 || dayLikes > 0 || dayComments > 0 || dayPosts > 0;
  const summary = list.slice(0, 12).map((e) => `${typeOf(e)}:${e && e.value}`).join(',');
  console.log('[game-club] sync', { userId, count: list.length, joined, joinTime, dayLikes, dayComments, dayPosts });
  await recordSyncDiag(sessionDoc && sessionDoc._id, {
    lastClubSyncAt: Date.now(),
    lastClubSyncOk: true,
    lastClubSyncErr: '',
    lastClubSyncJoined: joined,
    lastClubSyncJoinTime: joinTime,
    lastClubSyncCount: list.length,
    lastClubSyncSummary: summary,
  });
  return {
    joined,
    joinTime,
    dayLikes,
    dayComments,
    dayPosts,
    dataCount: list.length,
  };
}

module.exports = {
  upsertWxSession,
  handleGameClubSync,
  decrypt,
  typeOf,
  intVal,
};
