const maxPngBytes = 5 * 1024 * 1024;
const picture = /^\/p\/([a-f0-9]{32})$/;
const pngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
const noIndex = { "X-Robots-Tag": "noindex, nofollow", "X-Content-Type-Options": "nosniff" };

const instructions = `<!doctype html>
<html lang="zh-CN"><head><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>光的回响 · 星海作品</title>
<style>body{margin:0;background:#101522;color:#f7e4b8;font:1rem/1.6 system-ui,sans-serif}main{max-width:35rem;margin:16vh auto;padding:0 1.5rem}p{color:#ebddbf}</style>
</head><body><main><h1>光的回响</h1>
<p>扫描游戏结尾的二维码，下载你的星海作品。</p>
<p lang="en">Scan the code at the end of the game to download your Star Sea artwork.</p>
</main></body></html>`;

function response(status, headers = {}) {
  return new Response(null, { status, headers: { ...noIndex, ...headers } });
}

function isPng(buffer) {
  if (buffer.byteLength < 33) return false;
  const data = new DataView(buffer);
  return pngSignature.every((byte, i) => data.getUint8(i) === byte) &&
    data.getUint32(8) === 13 && data.getUint32(12) === 0x49484452 &&
    data.getUint32(16) > 0 && data.getUint32(20) > 0;
}

export default {
  async fetch(request, env) {
    const path = new URL(request.url).pathname;
    if (request.method === "GET" && path === "/")
      return new Response(instructions, { headers: { ...noIndex, "Content-Type": "text/html; charset=utf-8" } });
    const match = picture.exec(path);
    if (!match) return response(404);
    const id = match[1];
    if (request.method === "PUT") {
      if (!env.KEEPSAKE_UPLOAD_TOKEN || request.headers.get("X-Echoes-Upload-Key") !== env.KEEPSAKE_UPLOAD_TOKEN)
        return response(401);
      if (!env.BUCKET) return response(503);
      if (request.headers.get("Content-Type") !== "image/png") return response(415);
      if (Number(request.headers.get("Content-Length")) > maxPngBytes) return response(413);
      const png = await request.arrayBuffer();
      if (png.byteLength > maxPngBytes) return response(413);
      if (!isPng(png)) return response(415);
      await env.BUCKET.put(id, png);
      return response(204);
    }
    if (request.method !== "GET" && request.method !== "HEAD")
      return response(405, { Allow: "GET, HEAD, PUT" });
    if (!env.BUCKET) return response(503);
    const file = request.method === "HEAD" ? await env.BUCKET.head(id) : await env.BUCKET.get(id);
    if (!file) return response(404);
    return new Response(request.method === "HEAD" ? null : file.body, {
      headers: {
        ...noIndex,
        "Content-Type": "image/png",
        "Content-Disposition": 'attachment; filename="Echoes-of-Light.png"',
        "Content-Length": String(file.size),
        "Cache-Control": "private, max-age=86400"
      }
    });
  }
};
