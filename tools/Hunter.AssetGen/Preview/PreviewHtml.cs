namespace Hunter.AssetGen.Preview;

public static class PreviewHtml
{
    public const string Document = """
<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>Hunter.AssetGen Preview</title>
  <style>
    :root {
      color-scheme: dark;
      --bg: #0b0e17;
      --panel: #141926;
      --border: #263047;
      --text: #e2e8f0;
      --muted: #94a3b8;
      --accent: #38bdf8;
    }
    * { box-sizing: border-box; }
    body {
      margin: 0;
      font-family: ui-monospace, SFMono-Regular, Menlo, Monaco, Consolas, monospace;
      background: var(--bg);
      color: var(--text);
      display: flex;
      min-height: 100vh;
    }
    aside {
      width: 300px;
      background: var(--panel);
      border-right: 1px solid var(--border);
      padding: 16px;
      display: flex;
      flex-direction: column;
      gap: 14px;
    }
    h1 {
      margin: 0;
      font-size: 16px;
      color: var(--accent);
    }
    .control {
      display: flex;
      flex-direction: column;
      gap: 6px;
      font-size: 12px;
    }
    .row {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
    }
    select, input[type="range"], button {
      background: #0d111c;
      color: var(--text);
      border: 1px solid var(--border);
      border-radius: 4px;
      padding: 6px 8px;
      font-family: inherit;
      font-size: 12px;
    }
    button { cursor: pointer; }
    button:hover { border-color: var(--accent); }
    main {
      flex: 1;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      padding: 24px;
      gap: 12px;
    }
    canvas {
      border: 1px solid var(--border);
      image-rendering: pixelated;
      image-rendering: crisp-edges;
    }
    .status {
      font-size: 12px;
      color: var(--muted);
    }
    .status.error {
      color: #f87171;
    }
  </style>
</head>
<body>
  <aside>
    <h1>Hunter.AssetGen Preview</h1>

    <div class="control">
      <label for="poseSelect">Hunter Pose</label>
      <select id="poseSelect">
        <option value="idle">idle</option>
        <option value="run">run</option>
        <option value="jump">jump</option>
        <option value="fall">fall</option>
      </select>
    </div>

    <div class="control">
      <div class="row">
        <label for="playToggle">Animation</label>
        <button id="playToggle" type="button">Pause</button>
      </div>
      <span id="frameLabel" class="status">Frame 0</span>
    </div>

    <div class="control">
      <label for="weaponSelect">Weapon</label>
      <select id="weaponSelect">
        <option value="PulseRifle">Pulse Rifle</option>
        <option value="Shotgun">Shotgun</option>
        <option value="Railgun">Railgun</option>
        <option value="GrenadeLauncher">Grenade Launcher</option>
      </select>
    </div>

    <div class="control">
      <div class="row">
        <label for="aimSlider">Weapon Aim (360°)</label>
        <span id="aimValue">0°</span>
      </div>
      <input id="aimSlider" type="range" min="-180" max="180" step="1" value="0" />
    </div>

    <div class="control">
      <div class="row">
        <label for="zoomSlider">Zoom</label>
        <span id="zoomValue">8x</span>
      </div>
      <input id="zoomSlider" type="range" min="2" max="16" step="1" value="8" />
    </div>

    <div class="control">
      <label for="bgSelect">Background</label>
      <select id="bgSelect">
        <option value="#0d101b">Arena Dark (#0d101b)</option>
        <option value="#2a3142">Slate (#2a3142)</option>
        <option value="#e2e8f0">Light (#e2e8f0)</option>
        <option value="checker">Checkerboard</option>
      </select>
    </div>

    <div class="control">
      <label class="row">
        <span>Pixel Grid Overlay</span>
        <input id="gridToggle" type="checkbox" checked />
      </label>
    </div>

    <div class="control">
      <label class="row">
        <span>Show Muzzle Flash</span>
        <input id="muzzleToggle" type="checkbox" />
      </label>
    </div>

    <div id="statusText" class="status">Loading sprite sheet...</div>
  </aside>

  <main>
    <canvas id="previewCanvas" width="640" height="640"></canvas>
  </main>

  <script>
    const canvas = document.getElementById('previewCanvas');
    const ctx = canvas.getContext('2d');
    const poseSelect = document.getElementById('poseSelect');
    const playToggle = document.getElementById('playToggle');
    const frameLabel = document.getElementById('frameLabel');
    const weaponSelect = document.getElementById('weaponSelect');
    const aimSlider = document.getElementById('aimSlider');
    const aimValue = document.getElementById('aimValue');
    const zoomSlider = document.getElementById('zoomSlider');
    const zoomValue = document.getElementById('zoomValue');
    const bgSelect = document.getElementById('bgSelect');
    const gridToggle = document.getElementById('gridToggle');
    const muzzleToggle = document.getElementById('muzzleToggle');
    const statusText = document.getElementById('statusText');

    let sheetImage = null;
    let metadata = null;
    let currentVersion = -1;
    let playing = true;
    let frameIndex = 0;
    let lastTick = performance.now();

    function drawBackground(w, h, zoom) {
      const mode = bgSelect.value;
      if (mode === 'checker') {
        const size = Math.max(8, zoom);
        for (let y = 0; y < h; y += size) {
          for (let x = 0; x < w; x += size) {
            const even = ((x / size) + (y / size)) % 2 === 0;
            ctx.fillStyle = even ? '#1e2433' : '#2a3142';
            ctx.fillRect(x, y, size, size);
          }
        }
      } else {
        ctx.fillStyle = mode;
        ctx.fillRect(0, 0, w, h);
      }
    }

    function drawPixelGrid(w, h, zoom) {
      if (!gridToggle.checked || zoom < 3) return;
      ctx.save();
      ctx.strokeStyle = 'rgba(255, 255, 255, 0.12)';
      ctx.lineWidth = 1;
      ctx.beginPath();
      for (let x = 0; x <= w; x += zoom) {
        ctx.moveTo(x + 0.5, 0);
        ctx.lineTo(x + 0.5, h);
      }
      for (let y = 0; y <= h; y += zoom) {
        ctx.moveTo(0, y + 0.5);
        ctx.lineTo(w, y + 0.5);
      }
      ctx.stroke();
      ctx.restore();
    }

    function render(now) {
      requestAnimationFrame(render);
      if (!sheetImage || !metadata) return;

      const pose = poseSelect.value;
      const frames = metadata.hunter.animations[pose] || metadata.hunter.animations.idle;
      if (playing && frames.length > 1 && now - lastTick > 140) {
        frameIndex = (frameIndex + 1) % frames.length;
        lastTick = now;
      }
      if (frameIndex >= frames.length) frameIndex = 0;
      frameLabel.textContent = `Frame ${frameIndex + 1} / ${frames.length} (scale ${metadata.drawScale}:1)`;

      const zoom = parseInt(zoomSlider.value, 10);
      zoomValue.textContent = `${zoom}x`;

      const aimDeg = parseInt(aimSlider.value, 10);
      aimValue.textContent = `${aimDeg}°`;
      const aimRad = (aimDeg * Math.PI) / 180;
      const facing = Math.cos(aimRad) >= 0 ? 1 : -1;

      const w = canvas.width;
      const h = canvas.height;
      ctx.imageSmoothingEnabled = false;
      drawBackground(w, h, zoom);

      const centerX = Math.floor(w / 2);
      const centerY = Math.floor(h / 2);
      const bodyFrame = frames[frameIndex];
      const shoulder = metadata.hunter.shoulderPivot;

      // Align canvas grid to zoom pixels
      const bodyOriginX = Math.floor(centerX - (bodyFrame.width * zoom) / 2);
      const bodyOriginY = Math.floor(centerY - (bodyFrame.height * zoom) / 2);

      // 1. Hunter body (flipped horizontally when facing left)
      ctx.save();
      if (facing < 0) {
        ctx.translate(bodyOriginX + bodyFrame.width * zoom, bodyOriginY);
        ctx.scale(-1, 1);
        ctx.drawImage(
          sheetImage,
          bodyFrame.x, bodyFrame.y, bodyFrame.width, bodyFrame.height,
          0, 0, bodyFrame.width * zoom, bodyFrame.height * zoom);
      } else {
        ctx.drawImage(
          sheetImage,
          bodyFrame.x, bodyFrame.y, bodyFrame.width, bodyFrame.height,
          bodyOriginX, bodyOriginY, bodyFrame.width * zoom, bodyFrame.height * zoom);
      }
      ctx.restore();

      const shoulderX = bodyOriginX + (facing > 0 ? shoulder.x : bodyFrame.width - shoulder.x) * zoom;
      const shoulderY = bodyOriginY + shoulder.y * zoom;

      // 2. Aiming arm
      const arm = metadata.hunter.aimArm;
      ctx.save();
      ctx.translate(shoulderX, shoulderY);
      ctx.rotate(aimRad);
      if (facing < 0) ctx.scale(1, -1);
      ctx.drawImage(
        sheetImage,
        arm.frame.x, arm.frame.y, arm.frame.width, arm.frame.height,
        -arm.pivot.x * zoom, -arm.pivot.y * zoom,
        arm.frame.width * zoom, arm.frame.height * zoom);
      ctx.restore();

      // 3. Weapon
      const weaponKey = weaponSelect.value;
      const weapon = metadata.weapons[weaponKey];
      if (weapon) {
        ctx.save();
        ctx.translate(shoulderX, shoulderY);
        ctx.rotate(aimRad);
        if (facing < 0) ctx.scale(1, -1);
        ctx.drawImage(
          sheetImage,
          weapon.frame.x, weapon.frame.y, weapon.frame.width, weapon.frame.height,
          -weapon.pivot.x * zoom, -weapon.pivot.y * zoom,
          weapon.frame.width * zoom, weapon.frame.height * zoom);

        if (muzzleToggle.checked && metadata.muzzleFlash.frames.length > 0) {
          const mf = metadata.muzzleFlash.frames[0];
          const mp = metadata.muzzleFlash.pivot;
          ctx.drawImage(
            sheetImage,
            mf.x, mf.y, mf.width, mf.height,
            (weapon.muzzlePoint.x - mp.x) * zoom, (weapon.muzzlePoint.y - mp.y) * zoom,
            mf.width * zoom, mf.height * zoom);
        }
        ctx.restore();
      }

      drawPixelGrid(w, h, zoom);
    }

    async function reloadAssets(version) {
      try {
        const [jsonResp, img] = await Promise.all([
          fetch(`/sheet.json?v=${version}`, { cache: 'no-store' }),
          new Promise((resolve, reject) => {
            const image = new Image();
            image.onload = () => resolve(image);
            image.onerror = reject;
            image.src = `/sheet.png?v=${version}`;
          })
        ]);
        metadata = await jsonResp.json();
        sheetImage = img;
        currentVersion = version;
        statusText.className = 'status';
        statusText.textContent = `Watching recipes.json (v${version})`;
      } catch (err) {
        statusText.className = 'status error';
        statusText.textContent = `Reload failed: ${err}`;
      }
    }

    async function pollVersion() {
      try {
        const resp = await fetch('/api/version', { cache: 'no-store' });
        const data = await resp.json();
        if (data.error) {
          statusText.className = 'status error';
          statusText.textContent = `Recipe error: ${data.error}`;
        } else if (data.version !== currentVersion) {
          await reloadAssets(data.version);
        }
      } catch {
        statusText.className = 'status error';
        statusText.textContent = 'Disconnected from preview server';
      }
    }

    playToggle.addEventListener('click', () => {
      playing = !playing;
      playToggle.textContent = playing ? 'Pause' : 'Play';
    });

    poseSelect.addEventListener('change', () => {
      frameIndex = 0;
    });

    pollVersion();
    setInterval(pollVersion, 300);
    requestAnimationFrame(render);
  </script>
</body>
</html>
""";
}
