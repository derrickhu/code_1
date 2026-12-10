const https = require('https');
const { URL } = require('url');
const { httpError } = require('./http');
const { requireUser } = require('./auth');

// 真机 request 域名里没有微信/抖音头像域名，客户端改走这里中转。
const AVATAR_EXACT_HOSTS = new Set([
  'thirdwx.qlogo.cn',
  'wx.qlogo.cn',
  'mmbiz.qpic.cn',
  'thirdqq.qlogo.cn',
]);
const AVATAR_HOST_SUFFIXES = [
  '.douyinpic.com',
  '.byteacctimg.com',
  '.byteimg.com',
  '.pstatp.com',
  '.snssdk.com',
];
const AVATAR_MAX = 262144;

function isAllowedAvatarHost(hostname) {
  const h = String(hostname || '').toLowerCase();
  if (AVATAR_EXACT_HOSTS.has(h)) return true;
  for (const sfx of AVATAR_HOST_SUFFIXES) {
    if (h.endsWith(sfx)) return true;
  }
  return false;
}

function avatarUrlOf(raw) {
  let u;
  try { u = new URL(String(raw || '').trim()); } catch (_) { return null; }
  if (u.protocol !== 'https:' || !isAllowedAvatarHost(u.hostname)) return null;
  return u;
}

function isImage(buf) {
  if (!buf || buf.length < 8) return false;
  // Unity Texture2D.LoadImage 仅支持 JPEG 与 PNG（不解码 GIF），避免中转回客户端后解码失败。
  if (buf[0] === 0xff && buf[1] === 0xd8) return true;
  if (buf[0] === 0x89 && buf[1] === 0x50 && buf[2] === 0x4e && buf[3] === 0x47) return true;
  return false;
}

function readAvatar(url, redirects) {
  return new Promise((resolve, reject) => {
    const u = avatarUrlOf(url);
    if (!u) {
      reject(httpError(400, 'BAD_AVATAR', '头像地址不对'));
      return;
    }
    const req = https.get(u, { timeout: 8000, headers: { 'User-Agent': 'cunkou' } }, (res) => {
      const code = res.statusCode || 0;
      if (code >= 300 && code < 400 && res.headers.location && redirects < 2) {
        res.resume();
        let next = '';
        try { next = new URL(res.headers.location, u).toString(); } catch (_) { next = ''; }
        resolve(readAvatar(next, redirects + 1));
        return;
      }
      if (code !== 200) {
        res.resume();
        reject(httpError(502, 'AVATAR_FETCH', '头像下不来'));
        return;
      }
      const chunks = [];
      let size = 0;
      let failed = false;
      res.on('data', (c) => {
        if (failed) return;
        size += c.length;
        if (size > AVATAR_MAX) {
          failed = true;
          req.destroy();
          reject(httpError(413, 'AVATAR_BIG', '头像太大'));
          return;
        }
        chunks.push(c);
      });
      res.on('end', () => {
        if (failed) return;
        const buf = Buffer.concat(chunks);
        if (!isImage(buf)) {
          reject(httpError(502, 'AVATAR_FETCH', '头像下不来'));
          return;
        }
        resolve(buf);
      });
    });
    req.on('error', () => reject(httpError(502, 'AVATAR_FETCH', '头像下不来')));
    req.on('timeout', () => {
      req.destroy();
      reject(httpError(502, 'AVATAR_FETCH', '头像下不来'));
    });
  });
}

async function handleAvatar(req) {
  requireUser(req);
  const buf = await readAvatar(req.body && req.body.url, 0);
  return { b64: buf.toString('base64') };
}

module.exports = { handleAvatar };
