const { requireUser } = require('./auth');
const { getApp } = require('./db');
const { getCollectionName } = require('./config');

/**
 * 村口大战外星人 排行榜（集合按平台物理隔离：微信 cunkou_rank / cunkou_rank_likes；抖音 cunkou_tt_rank / cunkou_tt_rank_likes）：
 * - board = "stage"：按 stageScore（cleared * 1000 + stars）降序、同分按先达成（stageAt）在前
 * - board = "power"：按 power 降序、同分按先达成（powerAt）在前
 * - board = "escort"：按 escortScore（escortStage * 1000 + escortPorters）降序、同分按先达成（escortAt）在前，仅统计已参与劫外星补给的玩家
 * - board = "endless"：每周一 00:00 CST 自动翻新，按当周 endlessScore（endlessWave * 10000 + min(9999, endlessKills)）降序、同分按先达成（endlessAt）在前
 * - 生产榜单严格隔离 anon: 开发/编辑器测试账号，防止脏数据霸榜
 * - 支持微信与抖音真实头像（自动升级 http -> https）与昵称、性别同步
 * - 点赞接口（/rank/like）做服务端按日唯一防重 + 防自赞，彻底杜绝双倍计数与重放刷赞
 * - 首次访问若集合尚未创建，自动 createCollection 兜底；缺复合索引时内存稳定排序兜底
 */

const LIST_LIMIT = 50;
const MAX_STAGE = 200;
const MAX_POWER = 99999999;
const MAX_PORTERS = 500;
const MAX_ENDLESS_WAVE = 999;
const MAX_ENDLESS_KILLS = 999999;

function currentWeekKey(now = Date.now()) {
  const day = Math.floor((now + 8 * 3600 * 1000) / 86400000);
  const weekNo = Math.floor((day + 3) / 7);
  return `W${weekNo}`;
}

function db() {
  return getApp().database();
}

function isDevAccount(userId) {
  const id = String(userId || '').trim();
  return !id || id.startsWith('anon:');
}

function todayKey(now = Date.now()) {
  const d = new Date(now + 8 * 3600 * 1000);
  const y = d.getUTCFullYear();
  const m = String(d.getUTCMonth() + 1).padStart(2, '0');
  const day = String(d.getUTCDate()).padStart(2, '0');
  return `${y}-${m}-${day}`;
}

function isDupError(err) {
  const msg = String((err && (err.message || err.errMsg)) || err || '');
  const code = err && (err.code || err.errCode);
  return code === 11000 || code === 'DATABASE_DUPLICATE_KEY' || /E11000|duplicate key|already exists/i.test(msg);
}

function isCollectionMissingError(err) {
  if (!err) return false;
  const msg = String(err.message || err.errMsg || '');
  const code = err.code || err.errCode;
  return (
    code === 'DATABASE_COLLECTION_NOT_EXIST' ||
    code === -502005 ||
    msg.includes('DATABASE_COLLECTION_NOT_EXIST') ||
    msg.includes('Db or Table not exist') ||
    msg.includes('collection not exists')
  );
}

async function withCollection(colName, fn) {
  const database = db();
  try {
    return await fn(database.collection(colName), database);
  } catch (err) {
    if (isCollectionMissingError(err) && typeof database.createCollection === 'function') {
      try {
        await database.createCollection(colName);
      } catch (_) {}
      return await fn(database.collection(colName), database);
    }
    throw err;
  }
}

function cleanName(n) {
  const v = Array.from(String(n || '').replace(/[\u0000-\u001f<>]/g, '').trim()).slice(0, 16).join('');
  return v || '热心村民';
}

function isDefaultName(n) {
  const v = String(n || '').trim();
  return !v || v === '热心村民' || v === '微信用户' || v === '抖音用户' || /^幸福村[·.]\d{4}$/.test(v);
}

function cleanAvatar(u) {
  let v = String(u || '').trim();
  if (/^http:\/\/([a-z0-9-]+\.)?(qlogo\.cn|qpic\.cn|douyinpic\.com|byteimg\.com|byteacctimg\.com|toutiaostatic\.com|snssdk\.com|pstatp\.com)\//i.test(v)) {
    v = 'https://' + v.slice('http://'.length);
  }
  if (!/^https:\/\/\S{8,2000}$/.test(v)) return '';
  return v;
}

function cleanGender(g) {
  const n = Math.floor(Number(g) || 0);
  return n === 1 || n === 2 ? n : 0;
}

function cleanLineupIds(raw) {
  if (!Array.isArray(raw)) return [];
  return raw.slice(0, 4).map((x) => Math.max(0, Math.min(64, Math.floor(Number(x) || 0))));
}

function cleanLineupLvs(raw) {
  if (!Array.isArray(raw)) return [];
  return raw.slice(0, 4).map((x) => Math.max(1, Math.min(999, Math.floor(Number(x) || 1))));
}

async function findMine(col, userId) {
  const res = await col.where({ userId }).limit(1).get();
  return res && Array.isArray(res.data) ? res.data[0] : null;
}

async function fetchLikedToday(fromUserId, platform, day) {
  if (isDevAccount(fromUserId)) return [];
  const likesColName = getCollectionName('rank_likes', platform);
  try {
    return await withCollection(likesColName, async (likesCol) => {
      const res = await likesCol.where({ fromUserId, day }).limit(100).get();
      const rows = (res && Array.isArray(res.data)) ? res.data : [];
      return rows.map((r) => String(r.targetUserId || '')).filter(Boolean);
    });
  } catch (err) {
    console.warn('[rank] fetchLikedToday warn:', err && err.message ? err.message : err);
    return [];
  }
}

async function handleRankSubmit(req) {
  const { userId, platform } = requireUser(req);
  if (isDevAccount(userId)) {
    return { ok: true, skipped: 'dev_account' };
  }

  const body = req.body || {};
  const cleared = Math.max(0, Math.min(MAX_STAGE, Math.floor(Number(body.cleared) || 0)));
  const stars = Math.max(0, Math.min(MAX_STAGE * 3, Math.floor(Number(body.stars) || 0)));
  const power = Math.max(0, Math.min(MAX_POWER, Math.floor(Number(body.power) || 0)));
  const escortStage = Math.max(0, Math.min(MAX_STAGE, Math.floor(Number(body.escortStage) || 0)));
  const escortPorters = Math.max(0, Math.min(MAX_PORTERS, Math.floor(Number(body.escortPorters) || 0)));
  const curWeek = currentWeekKey(Date.now());
  const rawEndlessWeek = String(body.endlessWeek || '').trim();
  const incomingEndlessWave = rawEndlessWeek === curWeek
    ? Math.max(0, Math.min(MAX_ENDLESS_WAVE, Math.floor(Number(body.endlessWave) || 0)))
    : 0;
  const incomingEndlessKills = rawEndlessWeek === curWeek
    ? Math.max(0, Math.min(MAX_ENDLESS_KILLS, Math.floor(Number(body.endlessKills) || 0)))
    : 0;
  const hero = Math.max(0, Math.min(64, Math.floor(Number(body.hero) || 0)));
  const lordLv = Math.max(1, Math.min(200, Math.floor(Number(body.lordLv) || 1)));
  const equipSum = Math.max(0, Math.min(2000, Math.floor(Number(body.equipSum) || 0)));
  const colName = getCollectionName('rank', platform);

  return await withCollection(colName, async (col) => {
    const prev = await findMine(col, userId);
    const now = Date.now();

    const prevCleared = (prev && Number(prev.cleared)) || 0;
    const prevStars = (prev && Number(prev.stars)) || 0;
    const prevStageScore = (prev && Number(prev.stageScore)) || (prevCleared * 1000 + prevStars);
    const finalCleared = Math.max(cleared, prevCleared);
    const finalStars = Math.max(stars, prevStars);
    const finalStageScore = Math.max(finalCleared * 1000 + finalStars, prevStageScore);

    const prevPower = (prev && Number(prev.power)) || 0;
    const finalPower = Math.max(power, prevPower);

    const prevEscortStage = (prev && Number(prev.escortStage)) || 0;
    const prevEscortPorters = (prev && Number(prev.escortPorters)) || 0;
    const prevEscortScore = (prev && Number(prev.escortScore)) || (prevEscortPorters > 0 ? prevEscortStage * 1000 + prevEscortPorters : 0);
    const incomingEscortScore = escortPorters > 0 ? escortStage * 1000 + escortPorters : 0;
    const keepIncomingEscort = incomingEscortScore > prevEscortScore;
    const finalEscortStage = keepIncomingEscort ? escortStage : prevEscortStage;
    const finalEscortPorters = keepIncomingEscort ? escortPorters : prevEscortPorters;
    const finalEscortScore = keepIncomingEscort ? incomingEscortScore : prevEscortScore;

    // v1.5.0 每周重置无尽守卫周榜：仅保留当前周（curWeek）最高波次/击杀，跨周一自动翻新
    const prevSameWeek = prev && String(prev.endlessWeek || '') === curWeek;
    const prevEndlessWave = prevSameWeek ? (Number(prev.endlessWave) || 0) : 0;
    const prevEndlessKills = prevSameWeek ? (Number(prev.endlessKills) || 0) : 0;
    const prevEndlessScore = prevSameWeek ? (Number(prev.endlessScore) || (prevEndlessWave > 0 ? prevEndlessWave * 10000 + Math.min(9999, prevEndlessKills) : 0)) : 0;
    const incomingEndlessScore = incomingEndlessWave > 0 ? incomingEndlessWave * 10000 + Math.min(9999, incomingEndlessKills) : 0;
    const keepIncomingEndless = incomingEndlessScore > prevEndlessScore;
    const finalEndlessWeek = (keepIncomingEndless || prevSameWeek) ? curWeek : (prev && prev.endlessWeek ? String(prev.endlessWeek) : '');
    const finalEndlessWave = keepIncomingEndless ? incomingEndlessWave : prevEndlessWave;
    const finalEndlessKills = keepIncomingEndless ? incomingEndlessKills : prevEndlessKills;
    const finalEndlessScore = keepIncomingEndless ? incomingEndlessScore : prevEndlessScore;

    const stageAt = finalStageScore > prevStageScore ? now : ((prev && Number(prev.stageAt)) || now);
    const powerAt = finalPower > prevPower ? now : ((prev && Number(prev.powerAt)) || now);
    const escortAt = finalEscortScore > prevEscortScore
      ? now
      : ((prev && Number(prev.escortAt)) || (finalEscortScore > 0 ? now : 0));
    const endlessAt = keepIncomingEndless
      ? now
      : (prevSameWeek && prev && Number(prev.endlessAt) ? Number(prev.endlessAt) : (finalEndlessScore > 0 ? now : 0));

    const incomingName = cleanName(body.name);
    const prevName = prev && prev.name ? cleanName(prev.name) : '';
    const finalName = (!isDefaultName(incomingName) || isDefaultName(prevName)) ? incomingName : prevName;

    const incomingAvatar = cleanAvatar(body.avatar);
    const prevAvatar = prev ? cleanAvatar(prev.avatar) : '';
    const incomingGender = cleanGender(body.gender);
    const prevGender = prev ? cleanGender(prev.gender) : 0;
    const incomingLineup = cleanLineupIds(body.lineup);
    const incomingLineupLv = cleanLineupLvs(body.lineupLv);

    const doc = {
      userId,
      name: finalName,
      avatar: incomingAvatar || prevAvatar || '',
      gender: incomingGender || prevGender || 0,
      cleared: finalCleared,
      stars: finalStars,
      stageScore: finalStageScore,
      power: finalPower,
      escortStage: finalEscortStage,
      escortPorters: finalEscortPorters,
      escortScore: finalEscortScore,
      endlessWeek: finalEndlessWeek,
      endlessWave: finalEndlessWave,
      endlessKills: finalEndlessKills,
      endlessScore: finalEndlessScore,
      hero,
      lordLv,
      equipSum,
      lineup: incomingLineup.length > 0 ? incomingLineup : ((prev && Array.isArray(prev.lineup)) ? prev.lineup : []),
      lineupLv: incomingLineupLv.length > 0 ? incomingLineupLv : ((prev && Array.isArray(prev.lineupLv)) ? prev.lineupLv : []),
      likes: Math.max(0, Number(prev && prev.likes) || 0),
      stageAt,
      powerAt,
      escortAt,
      endlessAt,
      updatedAt: now,
    };

    if (prev && prev._id) {
      await col.doc(prev._id).update(doc);
    } else {
      try {
        await col.add(doc);
      } catch (err) {
        if (isDupError(err)) {
          const again = await findMine(col, userId);
          if (again && again._id) {
            doc.likes = Math.max(doc.likes, Number(again.likes) || 0);
            await col.doc(again._id).update(doc);
          }
        } else {
          throw err;
        }
      }
    }
    return { ok: true };
  });
}

function parseBoard(raw) {
  const b = String(raw || 'stage').trim().toLowerCase();
  if (b === 'power') return 'power';
  if (b === 'escort') return 'escort';
  if (b === 'endless') return 'endless';
  return 'stage';
}

async function handleRankList(req) {
  const { userId, platform } = requireUser(req);
  const body = req.body || {};
  const board = parseBoard(body.board);
  const scoreField = board === 'power' ? 'power' : board === 'escort' ? 'escortScore' : board === 'endless' ? 'endlessScore' : 'stageScore';
  const timeField = board === 'power' ? 'powerAt' : board === 'escort' ? 'escortAt' : board === 'endless' ? 'endlessAt' : 'stageAt';
  const colName = getCollectionName('rank', platform);
  const day = todayKey();
  const curWeek = currentWeekKey();

  return await withCollection(colName, async (col, database) => {
    const _ = database.command;
    const baseQuery = board === 'escort'
      ? col.where({ escortScore: _.gt(0) })
      : board === 'endless'
        ? col.where({ endlessWeek: curWeek, endlessScore: _.gt(0) })
        : col;

    let rawRows = [];
    try {
      const topRes = await baseQuery
        .orderBy(scoreField, 'desc')
        .orderBy(timeField, 'asc')
        .limit(LIST_LIMIT)
        .get();
      rawRows = (topRes && Array.isArray(topRes.data)) ? topRes.data : [];
    } catch (_) {
      const fallbackRes = await baseQuery
        .orderBy(scoreField, 'desc')
        .limit(100)
        .get();
      rawRows = (fallbackRes && Array.isArray(fallbackRes.data)) ? fallbackRes.data : [];
      rawRows.sort((a, b) => {
        const ds = (Number(b[scoreField]) || 0) - (Number(a[scoreField]) || 0);
        if (ds !== 0) return ds;
        return (Number(a[timeField]) || 0) - (Number(b[timeField]) || 0);
      });
      rawRows = rawRows.slice(0, LIST_LIMIT);
    }

    const [me, countRes, likedToday] = await Promise.all([
      isDevAccount(userId) ? Promise.resolve(null) : findMine(col, userId),
      baseQuery.count(),
      fetchLikedToday(userId, platform, day),
    ]);

    const top = rawRows
      .filter((r) => r && !isDevAccount(r.userId))
      .map((r) => ({
        userId: String(r.userId || ''),
        name: cleanName(r.name),
        avatar: cleanAvatar(r.avatar),
        gender: cleanGender(r.gender),
        cleared: Number(r.cleared) || 0,
        stars: Number(r.stars) || 0,
        power: Number(r.power) || 0,
        escortStage: Number(r.escortStage) || 0,
        escortPorters: Number(r.escortPorters) || 0,
        escortScore: Number(r.escortScore) || 0,
        endlessWeek: String(r.endlessWeek || ''),
        endlessWave: String(r.endlessWeek || '') === curWeek ? (Number(r.endlessWave) || 0) : 0,
        endlessKills: String(r.endlessWeek || '') === curWeek ? (Number(r.endlessKills) || 0) : 0,
        endlessScore: String(r.endlessWeek || '') === curWeek ? (Number(r.endlessScore) || 0) : 0,
        hero: Number(r.hero) || 0,
        lordLv: Number(r.lordLv) || 1,
        equipSum: Number(r.equipSum) || 0,
        lineup: Array.isArray(r.lineup) ? r.lineup : [],
        lineupLv: Array.isArray(r.lineupLv) ? r.lineupLv : [],
        likes: Math.max(0, Number(r.likes) || 0),
        me: r.userId === userId,
      }));

    let rank = 0;
    const myLikes = Math.max(0, Number(me && me.likes) || 0);
    if (me) {
      const myScore = Number(me[scoreField]) || 0;
      const eligible = board === 'escort'
        ? myScore > 0
        : board === 'endless'
          ? (String(me.endlessWeek || '') === curWeek && myScore > 0)
          : true;
      if (eligible) {
        const at = top.findIndex((r) => r.me);
        if (at >= 0) {
          rank = at + 1;
        } else {
          const myTime = Number(me[timeField]) || 0;
          const higherFilter = board === 'endless'
            ? { endlessWeek: curWeek, [scoreField]: _.gt(myScore) }
            : { [scoreField]: _.gt(myScore) };
          const earlierFilter = board === 'endless'
            ? { endlessWeek: curWeek, [scoreField]: myScore, [timeField]: _.lt(myTime) }
            : { [scoreField]: myScore, [timeField]: _.lt(myTime) };
          const [higher, earlier] = await Promise.all([
            col.where(higherFilter).count(),
            col.where(earlierFilter).count(),
          ]);
          rank = ((higher && higher.total) || 0) + ((earlier && earlier.total) || 0) + 1;
        }
      }
    }

    return {
      board,
      top,
      rank,
      total: (countRes && countRes.total) || 0,
      myLikes,
      likedToday,
    };
  });
}

async function handleRankLike(req) {
  const { userId, platform } = requireUser(req);
  const body = req.body || {};
  const targetId = String(body.targetId || '').trim().slice(0, 80);
  if (!targetId) return { ok: true, likes: 0, alreadyLiked: false };
  if (targetId === userId) return { ok: true, likes: 0, selfBlocked: true, alreadyLiked: false };
  if (isDevAccount(userId)) return { ok: true, likes: 0, skipped: 'dev_account', alreadyLiked: false };

  const colName = getCollectionName('rank', platform);
  const likesColName = getCollectionName('rank_likes', platform);

  return await withCollection(colName, async (col, database) => {
    const _ = database.command;
    const row = await findMine(col, targetId);
    if (!row || !row._id) return { ok: true, likes: 0, alreadyLiked: false };
    const currentLikes = Math.max(0, Number(row.likes) || 0);

    const day = todayKey();
    const inserted = await withCollection(likesColName, async (likesCol) => {
      const existed = await likesCol
        .where({ fromUserId: userId, day, targetUserId: targetId })
        .limit(1)
        .get();
      if (existed && Array.isArray(existed.data) && existed.data.length > 0) {
        return false;
      }
      try {
        await likesCol.add({
          fromUserId: userId,
          targetUserId: targetId,
          day,
          createdAt: Date.now(),
        });
        return true;
      } catch (err) {
        if (isDupError(err)) return false;
        throw err;
      }
    });

    if (!inserted) {
      return { ok: true, likes: currentLikes, alreadyLiked: true };
    }

    await col.doc(row._id).update({ likes: _.inc(1) });
    return { ok: true, likes: currentLikes + 1, alreadyLiked: false };
  });
}

module.exports = {
  handleRankSubmit,
  handleRankList,
  handleRankLike,
};
