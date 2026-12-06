/* Code Geass · C.C. Geass Covenant — Renderer Payload (Birthday Gift Edition for 瑾瑜)
 * Unified renderer engine shared by both Codex-CC-Covenant.exe and codex-cc-runtime.mjs:
 *  - Pixel-symmetric Flexbox top-bar Geass plaque (click to replay Jinyu's Birthday Ceremony)
 *  - 5-Act 120fps pure-GPU Birthday Ceremony -> Infinite serene orbiting/breathing loop -> Click to enter
 *  - Decoupled 4-stage 120fps Day/Night ceremony + native Electron titlebar symbolColor sync
 *  - Pre-mounted WAAPI compositor-thread 120fps send-message Geass pulse (zero DOM allocation)
 */
(() => {
  const ASSETS_STYLE_ID = 'cc-geass-covenant-assets';
  const SKIN_STYLE_ID = 'cc-geass-covenant-skin';
  const INTRO_OVERLAY_ID = 'cc-geass-launch-ceremony';
  const INTRO_STYLE_ID = 'cc-geass-launch-ceremony-style';
  const RELIC_BTN_ID = 'cc-geass-relic-btn';
  const PLAQUE_BTN_ID = 'cc-geass-plaque-btn';
  const PULSE_HOST_ID = 'cc-geass-pulse-host';
  const RELIC_STYLE_ID = 'cc-geass-relic-style';
  const BDAY_SEEN_KEY = 'cc_geass_jinyu_bday_seen_v1';

  const GEASS_SIGIL_PATHS =
    '<path d="M120 144 C108 118, 92 98, 66 84 C40 70, 18 52, 8 26 C28 40, 52 46, 78 52 C54 34, 38 18, 30 8 C56 18, 84 36, 104 66 C96 80, 102 96, 120 120 C138 96, 144 80, 136 66 C156 36, 184 18, 210 8 C202 18, 186 34, 162 52 C188 46, 212 40, 232 26 C222 52, 200 70, 174 84 C148 98, 132 118, 120 144 Z M120 112 C108 92, 92 78, 72 68 C94 72, 110 84, 120 100 C130 84, 146 72, 168 68 C148 78, 132 92, 120 112 Z" fill-rule="evenodd"/>' +
    '<path d="M114 78 C108 54, 102 36, 94 22 C106 34, 114 52, 120 74 C126 52, 134 34, 146 22 C138 36, 132 54, 126 78 C123 84, 117 84, 114 78 Z"/>';

  const CORNER_FILIGREE_SVG =
    '<svg viewBox="0 0 64 64" fill="none" aria-hidden="true">' +
      '<path d="M2 46 V8 Q2 2 8 2 H46" stroke="currentColor" stroke-width="1.2" opacity="0.72"/>' +
      '<path d="M9 32 V12 Q9 9 12 9 H32" stroke="currentColor" stroke-width="0.85" opacity="0.48"/>' +
      '<polygon points="9,9 14,9 9,14" fill="currentColor" opacity="0.75"/>' +
      '<circle cx="48" cy="2" r="1.6" fill="currentColor" opacity="0.72"/>' +
      '<circle cx="2" cy="48" r="1.6" fill="currentColor" opacity="0.72"/>' +
    '</svg>';

  function buildCeremonyCss(startHidden) {
    return `
#${INTRO_OVERLAY_ID} {
  position: fixed;
  inset: 0;
  z-index: 2147483640;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  overflow: hidden;
  cursor: pointer;
  user-select: none;
  contain: strict;
  opacity: ${startHidden ? '0' : '1'};
  background: radial-gradient(circle at 50% 44%, #192622 0%, #0a100e 52%, #040706 100%);
  will-change: opacity;
  transition: opacity ${startHidden ? '0.26s' : '0.54s'} cubic-bezier(0.22, 1, 0.36, 1);
}
html[data-theme="light"] #${INTRO_OVERLAY_ID}:not([data-target-mode]),
#${INTRO_OVERLAY_ID}[data-target-mode="light"] {
  background: radial-gradient(circle at 50% 44%, #fffdf7 0%, #f4eee1 54%, #e6dcc8 100%);
}
#${INTRO_OVERLAY_ID}.cc-curtain-in { opacity: 1; }
#${INTRO_OVERLAY_ID}.cc-intro-out {
  opacity: 0;
  pointer-events: none;
  transition: opacity 0.56s cubic-bezier(0.22, 1, 0.36, 1);
}

#${INTRO_OVERLAY_ID} .cc-stage {
  position: relative;
  width: min(400px, 64vmin);
  height: min(400px, 64vmin);
  display: flex;
  align-items: center;
  justify-content: center;
  contain: layout style;
}
#${INTRO_OVERLAY_ID}.cc-bday .cc-stage {
  width: min(410px, 64vmin);
  height: min(410px, 64vmin);
}
#${INTRO_OVERLAY_ID} .cc-wave {
  position: absolute;
  width: 156px;
  height: 156px;
  border-radius: 50%;
  border: 1.5px solid rgba(217, 56, 82, 0.84);
  opacity: 0;
  transform: translate3d(0, 0, 0) scale(0.45);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-playing .cc-wave-1 { animation: ccGpuWave 1.25s cubic-bezier(0.16, 1, 0.3, 1) 0.28s forwards; }
#${INTRO_OVERLAY_ID}.cc-playing .cc-wave-2 {
  border-color: rgba(223, 184, 103, 0.68);
  animation: ccGpuWaveWide 1.55s cubic-bezier(0.16, 1, 0.3, 1) 0.64s forwards;
}
#${INTRO_OVERLAY_ID} .cc-title {
  font-family: "Georgia", "Times New Roman", serif;
  font-size: 13px;
  letter-spacing: 0.34em;
  text-indent: 0.34em;
  color: #dfb867;
  text-transform: uppercase;
}
html[data-theme="light"] #${INTRO_OVERLAY_ID}:not([data-target-mode]) .cc-title,
#${INTRO_OVERLAY_ID}[data-target-mode="light"] .cc-title { color: #876216; }
#${INTRO_OVERLAY_ID} .cc-sub {
  font-size: 11px;
  letter-spacing: 0.22em;
  text-indent: 0.22em;
  color: rgba(212, 188, 128, 0.84);
}
html[data-theme="light"] #${INTRO_OVERLAY_ID}:not([data-target-mode]) .cc-sub,
#${INTRO_OVERLAY_ID}[data-target-mode="light"] .cc-sub { color: rgba(114, 88, 34, 0.86); }

/* --- Unified 5-Act Theatrical GPU Stage (Slim Compositor Layers for Silk-Smooth Cold Boot) --- */
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-corners {
  position: fixed;
  inset: 0;
  pointer-events: none;
  opacity: 0;
  transform: translate3d(0, 0, 0) scale(0.985);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-corners {
  animation: ccCornersIn 0.95s cubic-bezier(0.16, 1, 0.3, 1) 0.22s forwards;
}
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-corner {
  position: fixed;
  width: 56px;
  height: 56px;
  color: rgba(223, 184, 103, 0.65);
  pointer-events: none;
  opacity: 0.72;
}
html[data-theme="light"] #${INTRO_OVERLAY_ID}.cc-cinematic:not([data-target-mode]) .cc-corner,
#${INTRO_OVERLAY_ID}.cc-cinematic[data-target-mode="light"] .cc-corner { color: rgba(154, 114, 38, 0.62); }
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-corner-tl { top: 24px; left: 24px; }
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-corner-tr { top: 24px; right: 24px; transform: scaleX(-1); }
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-corner-bl { bottom: 24px; left: 24px; transform: scaleY(-1); }
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-corner-br { bottom: 24px; right: 24px; transform: scale(-1, -1); }

/* Reveal wrappers (play once forwards) housing 2 unified counter-rotating astrolabe SVGs -> ZERO handoff jump! */
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-rev {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  opacity: 0;
  transform: translate3d(0, 0, 0) scale(0.88);
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-rev-outer { animation: ccRevealScale 1.15s cubic-bezier(0.16, 1, 0.3, 1) 0.04s forwards; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-rev-inner { animation: ccRevealScale 1.25s cubic-bezier(0.16, 1, 0.3, 1) 0.16s forwards; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-rev-bird  { animation: ccRevealBird  1.05s cubic-bezier(0.16, 1, 0.3, 1) 0.22s forwards; }

#${INTRO_OVERLAY_ID}.cc-cinematic .cc-astrolabe-outer {
  width: 118%;
  height: 118%;
  contain: strict;
  will-change: transform;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-astrolabe-inner {
  width: 100%;
  height: 100%;
  contain: strict;
  will-change: transform;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-spin-outer { animation: ccOrbitCW  52s linear infinite; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-spin-inner { animation: ccOrbitCCW 34s linear infinite; }

/* Breathing crimson bird & dual celestial halo */
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-bird-breathe {
  position: relative;
  display: flex;
  align-items: center;
  justify-content: center;
  will-change: transform;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-bird-breathe {
  animation: ccBirdBreathe 4.6s ease-in-out infinite;
}
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-sigil-svg {
  position: relative;
  z-index: 2;
  height: auto;
  opacity: 1;
  transform: translate3d(0, 0, 0);
  width: min(198px, 33vmin);
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-sigil-glow {
  position: absolute;
  border-radius: 50%;
  opacity: 0.92;
  transform: translate3d(0, 0, 0);
  width: min(290px, 48vmin);
  height: min(290px, 48vmin);
  background: radial-gradient(circle, rgba(217, 56, 82, 0.44) 0%, rgba(223, 184, 103, 0.16) 44%, transparent 72%);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-sigil-glow {
  animation: ccHaloBreathe 4.6s ease-in-out infinite;
}

/* Perpetual gentle heartbeat resonance ring */
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-bday-pulse-loop {
  position: absolute;
  width: 170px;
  height: 170px;
  border-radius: 50%;
  border: 1px solid rgba(223, 184, 103, 0.50);
  opacity: 0;
  transform: translate3d(0, 0, 0) scale(0.75);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-bday-pulse-loop {
  animation: ccLoopPulse 4.4s cubic-bezier(0.16, 1, 0.3, 1) 2.0s infinite;
}

/* Parting flash wave when closing (both birthday click-to-enter and daily auto-close) */
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-exit-wave {
  position: absolute;
  width: 180px;
  height: 180px;
  border-radius: 50%;
  border: 2px solid rgba(242, 214, 148, 0.92);
  opacity: 0;
  transform: translate3d(0, 0, 0) scale(0.6);
  pointer-events: none;
  will-change: transform, opacity;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-bday-closing .cc-exit-wave {
  animation: ccExitFlash 0.52s cubic-bezier(0.16, 1, 0.3, 1) forwards;
}

/* Staggered gilded caption */
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-bday-caption {
  margin-top: -12px;
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 8px;
  z-index: 4;
  text-align: center;
  padding: 0 24px;
}
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-stagger {
  opacity: 0;
  transform: translate3d(0, 12px, 0);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID}.cc-cinematic .cc-bday-rule {
  width: 200px;
  height: 1px;
  background: linear-gradient(90deg, transparent 0%, rgba(223, 184, 103, 0.92) 50%, transparent 100%);
  opacity: 0;
  transform: scaleX(0.1);
  will-change: transform, opacity;
}
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-bday-rule { animation: ccRuleUnfold 0.85s cubic-bezier(0.16, 1, 0.3, 1) 0.55s forwards; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-st-fast-1 { animation: ccLineIn 0.80s cubic-bezier(0.16, 1, 0.3, 1) 0.68s forwards; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-st-fast-2 { animation: ccLineIn 0.80s cubic-bezier(0.16, 1, 0.3, 1) 0.92s forwards; }
#${INTRO_OVERLAY_ID}.cc-bday.cc-playing .cc-bday-rule      { animation: ccRuleUnfold 0.95s cubic-bezier(0.16, 1, 0.3, 1) 0.95s forwards; }
#${INTRO_OVERLAY_ID}.cc-bday.cc-playing .cc-st-1           { animation: ccLineIn 0.95s cubic-bezier(0.16, 1, 0.3, 1) 1.22s forwards; }
#${INTRO_OVERLAY_ID}.cc-bday.cc-playing .cc-st-2           { animation: ccLineIn 0.90s cubic-bezier(0.16, 1, 0.3, 1) 1.72s forwards; }
#${INTRO_OVERLAY_ID}.cc-bday.cc-playing .cc-st-3           { animation: ccLineIn 0.95s cubic-bezier(0.16, 1, 0.3, 1) 2.15s forwards; }
#${INTRO_OVERLAY_ID}.cc-bday.cc-playing .cc-st-4           { animation: ccLineIn 0.95s cubic-bezier(0.16, 1, 0.3, 1) 2.58s forwards; }
#${INTRO_OVERLAY_ID}.cc-bday.cc-playing .cc-st-cta         { animation: ccLineIn 0.95s cubic-bezier(0.16, 1, 0.3, 1) 3.10s forwards; }

#${INTRO_OVERLAY_ID} .cc-bday-badge {
  font-family: "Georgia", "Songti SC", "STSong", "Microsoft YaHei", serif;
  font-size: 20px;
  font-weight: 600;
  letter-spacing: 0.30em;
  text-indent: 0.30em;
  color: #f4dca0;
}
html[data-theme="light"] #${INTRO_OVERLAY_ID}:not([data-target-mode]) .cc-bday-badge,
#${INTRO_OVERLAY_ID}[data-target-mode="light"] .cc-bday-badge { color: #8c6419; }

#${INTRO_OVERLAY_ID} .cc-bday-wish {
  font-family: "PingFang SC", "Microsoft YaHei", "Segoe UI", sans-serif;
  font-size: 13.5px;
  letter-spacing: 0.20em;
  text-indent: 0.20em;
  color: rgba(242, 230, 198, 0.92);
  line-height: 1.5;
}
#${INTRO_OVERLAY_ID} .cc-bday-wish-sub {
  font-size: 12.5px;
  color: rgba(226, 208, 166, 0.84);
}
html[data-theme="light"] #${INTRO_OVERLAY_ID}:not([data-target-mode]) .cc-bday-wish,
#${INTRO_OVERLAY_ID}[data-target-mode="light"] .cc-bday-wish { color: rgba(68, 52, 22, 0.92); }
html[data-theme="light"] #${INTRO_OVERLAY_ID}:not([data-target-mode]) .cc-bday-wish-sub,
#${INTRO_OVERLAY_ID}[data-target-mode="light"] .cc-bday-wish-sub { color: rgba(98, 76, 34, 0.84); }

#${INTRO_OVERLAY_ID} .cc-bday-cta-pill {
  margin-top: 14px;
  padding: 7px 22px;
  border-radius: 999px;
  border: 1px solid rgba(223, 184, 103, 0.42);
  background: rgba(223, 184, 103, 0.08);
  font-size: 11px;
  letter-spacing: 0.24em;
  text-indent: 0.24em;
  color: #e8cf90;
  will-change: transform, opacity;
  transition: background-color 0.18s ease, border-color 0.18s ease, transform 0.18s ease;
}
#${INTRO_OVERLAY_ID}:hover .cc-bday-cta-pill {
  background: rgba(223, 184, 103, 0.15);
  border-color: rgba(223, 184, 103, 0.68);
}
html[data-theme="light"] #${INTRO_OVERLAY_ID}:not([data-target-mode]) .cc-bday-cta-pill {
  border-color: rgba(169, 129, 49, 0.44);
  background: rgba(169, 129, 49, 0.08);
  color: #876216;
}
#${INTRO_OVERLAY_ID}.cc-bday.cc-playing .cc-cta-breathe {
  animation: ccCtaBreathe 3.2s ease-in-out 3.8s infinite;
}

/* Opening burst sparks + continuous gentle ambient starlight motes */
#${INTRO_OVERLAY_ID} .cc-spark {
  position: absolute;
  width: 5px;
  height: 5px;
  border-radius: 50%;
  background: #f2da9c;
  opacity: 0;
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID} .cc-spark.cc-crimson { background: #e64c66; width: 4px; height: 4px; }
#${INTRO_OVERLAY_ID}.cc-playing .cc-s1 { animation: ccSpark1 2.4s cubic-bezier(0.16, 1, 0.3, 1) 0.32s forwards; }
#${INTRO_OVERLAY_ID}.cc-playing .cc-s2 { animation: ccSpark2 2.6s cubic-bezier(0.16, 1, 0.3, 1) 0.40s forwards; }
#${INTRO_OVERLAY_ID}.cc-playing .cc-s3 { animation: ccSpark3 2.3s cubic-bezier(0.16, 1, 0.3, 1) 0.48s forwards; }
#${INTRO_OVERLAY_ID}.cc-playing .cc-s4 { animation: ccSpark4 2.7s cubic-bezier(0.16, 1, 0.3, 1) 0.36s forwards; }
#${INTRO_OVERLAY_ID}.cc-playing .cc-s5 { animation: ccSpark5 2.5s cubic-bezier(0.16, 1, 0.3, 1) 0.52s forwards; }
#${INTRO_OVERLAY_ID}.cc-playing .cc-s6 { animation: ccSpark6 2.4s cubic-bezier(0.16, 1, 0.3, 1) 0.44s forwards; }

#${INTRO_OVERLAY_ID} .cc-mote {
  position: absolute;
  width: 4px;
  height: 4px;
  border-radius: 50%;
  background: #f0d797;
  opacity: 0;
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${INTRO_OVERLAY_ID} .cc-mote.cc-crimson { background: #e34a64; width: 3.5px; height: 3.5px; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-m1 { left: 16%; top: 68%; animation: ccMoteFloat 7.2s ease-in-out 0.6s infinite; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-m2 { left: 82%; top: 72%; animation: ccMoteFloat 8.4s ease-in-out 1.2s infinite; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-m3 { left: 26%; top: 34%; animation: ccMoteFloat 9.1s ease-in-out 1.8s infinite; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-m4 { left: 75%; top: 30%; animation: ccMoteFloat 7.8s ease-in-out 0.9s infinite; }
#${INTRO_OVERLAY_ID}.cc-cinematic.cc-playing .cc-m5 { left: 12%; top: 48%; animation: ccMoteFloat 8.8s ease-in-out 2.0s infinite; }

@keyframes ccGpuRingOuter {
  0%   { opacity: 0; transform: translate3d(0, 0, 0) scale(0.80) rotate(-26deg); }
  24%  { opacity: 0.90; transform: translate3d(0, 0, 0) scale(1.00) rotate(-4deg); }
  76%  { opacity: 0.86; transform: translate3d(0, 0, 0) scale(1.03) rotate(12deg); }
  100% { opacity: 0; transform: translate3d(0, 0, 0) scale(1.12) rotate(22deg); }
}
@keyframes ccGpuRingInner {
  0%   { opacity: 0; transform: translate3d(0, 0, 0) scale(0.84) rotate(24deg); }
  24%  { opacity: 0.88; transform: translate3d(0, 0, 0) scale(1.00) rotate(6deg); }
  76%  { opacity: 0.84; transform: translate3d(0, 0, 0) scale(1.02) rotate(-14deg); }
  100% { opacity: 0; transform: translate3d(0, 0, 0) scale(1.10) rotate(-26deg); }
}
@keyframes ccGpuWave {
  0%   { opacity: 0; transform: translate3d(0, 0, 0) scale(0.45); }
  20%  { opacity: 0.86; }
  100% { opacity: 0; transform: translate3d(0, 0, 0) scale(2.60); }
}
@keyframes ccGpuWaveWide {
  0%   { opacity: 0; transform: translate3d(0, 0, 0) scale(0.55); }
  22%  { opacity: 0.72; }
  100% { opacity: 0; transform: translate3d(0, 0, 0) scale(3.35); }
}
@keyframes ccGpuSigil {
  0%   { opacity: 0; transform: translate3d(0, 0, 0) scale(0.76); }
  28%  { opacity: 1; transform: translate3d(0, 0, 0) scale(1.01); }
  74%  { opacity: 1; transform: translate3d(0, 0, 0) scale(1.04); }
  100% { opacity: 0; transform: translate3d(0, 0, 0) scale(1.12); }
}
@keyframes ccGpuCaption {
  0%   { opacity: 0; transform: translate3d(0, 8px, 0); }
  26%  { opacity: 1; transform: translate3d(0, 0, 0); }
  78%  { opacity: 1; transform: translate3d(0, 0, 0); }
  100% { opacity: 0; transform: translate3d(0, -4px, 0); }
}
@keyframes ccCornersIn   { 0% { opacity: 0; transform: translate3d(0, 0, 0) scale(0.985); } 100% { opacity: 1; transform: translate3d(0, 0, 0) scale(1); } }
@keyframes ccRevealScale { 0% { opacity: 0; transform: translate3d(0, 0, 0) scale(0.88); } 100% { opacity: 1; transform: translate3d(0, 0, 0) scale(1); } }
@keyframes ccRevealBird  { 0% { opacity: 0; transform: translate3d(0, 0, 0) scale(0.86); } 65% { opacity: 1; transform: translate3d(0, 0, 0) scale(1.03); } 100% { opacity: 1; transform: translate3d(0, 0, 0) scale(1); } }
@keyframes ccOrbitCW  { from { transform: rotate(0deg); } to { transform: rotate(360deg); } }
@keyframes ccOrbitCCW { from { transform: rotate(0deg); } to { transform: rotate(-360deg); } }
@keyframes ccBirdBreathe {
  0%, 100% { transform: translate3d(0, 0, 0) scale(1.00); }
  50%      { transform: translate3d(0, -4px, 0) scale(1.038); }
}
@keyframes ccHaloBreathe {
  0%, 100% { opacity: 0.78; transform: translate3d(0, 0, 0) scale(0.96); }
  50%      { opacity: 1.00; transform: translate3d(0, 0, 0) scale(1.08); }
}
@keyframes ccLoopPulse {
  0%   { opacity: 0; transform: translate3d(0, 0, 0) scale(0.78); }
  18%  { opacity: 0.56; }
  100% { opacity: 0; transform: translate3d(0, 0, 0) scale(2.45); }
}
@keyframes ccExitFlash {
  0%   { opacity: 0.92; transform: translate3d(0, 0, 0) scale(0.68); }
  100% { opacity: 0; transform: translate3d(0, 0, 0) scale(3.40); }
}
@keyframes ccRuleUnfold { 0% { opacity: 0; transform: scaleX(0.1); } 100% { opacity: 1; transform: scaleX(1); } }
@keyframes ccLineIn     { 0% { opacity: 0; transform: translate3d(0, 12px, 0); } 100% { opacity: 1; transform: translate3d(0, 0, 0); } }
@keyframes ccCtaBreathe {
  0%, 100% { opacity: 0.72; transform: translate3d(0, 0, 0) scale(1); }
  50%      { opacity: 1.00; transform: translate3d(0, -1px, 0) scale(1.025); }
}
@keyframes ccMoteFloat {
  0%   { opacity: 0; transform: translate3d(0, 22px, 0) scale(0.5); }
  22%  { opacity: 0.82; }
  75%  { opacity: 0.68; }
  100% { opacity: 0; transform: translate3d(12px, -68px, 0) scale(1.1); }
}
@keyframes ccSpark1 { 0% { opacity: 0; transform: translate3d(0,0,0) scale(0.3); } 25% { opacity: 0.92; } 100% { opacity: 0; transform: translate3d(-148px,-122px,0) scale(1.2); } }
@keyframes ccSpark2 { 0% { opacity: 0; transform: translate3d(0,0,0) scale(0.3); } 25% { opacity: 0.88; } 100% { opacity: 0; transform: translate3d(154px,-108px,0) scale(1.1); } }
@keyframes ccSpark3 { 0% { opacity: 0; transform: translate3d(0,0,0) scale(0.3); } 25% { opacity: 0.85; } 100% { opacity: 0; transform: translate3d(-168px,52px,0) scale(1.0); } }
@keyframes ccSpark4 { 0% { opacity: 0; transform: translate3d(0,0,0) scale(0.3); } 25% { opacity: 0.92; } 100% { opacity: 0; transform: translate3d(164px,68px,0) scale(1.15); } }
@keyframes ccSpark5 { 0% { opacity: 0; transform: translate3d(0,0,0) scale(0.3); } 25% { opacity: 0.80; } 100% { opacity: 0; transform: translate3d(-76px,-168px,0) scale(0.95); } }
@keyframes ccSpark6 { 0% { opacity: 0; transform: translate3d(0,0,0) scale(0.3); } 25% { opacity: 0.86; } 100% { opacity: 0; transform: translate3d(88px,-162px,0) scale(1.1); } }
`;
  }

  function buildCinematicCeremonyHtml(isBirthday, subtitleText) {
    // 12 slender golden celestial sunbeams merged cleanly into the outer astrolabe coordinate space (220, 220)
    let rayPaths = '';
    for (let i = 0; i < 12; i++) {
      const deg = i * 30;
      const len = i % 2 === 0 ? 196 : 164;
      rayPaths +=
        '<polygon points="220,' + (220 - len) + ' 222.2,220 217.8,220" fill="rgba(223,184,103,' +
        (i % 2 === 0 ? '0.24' : '0.13') + ')" transform="rotate(' + deg + ' 220 220)"/>';
    }
    // 24 outer horological degree ticks centered on (220, 220)
    let ticks = '';
    for (let i = 0; i < 24; i++) {
      const deg = i * 15;
      const major = i % 6 === 0;
      ticks +=
        '<line x1="220" y1="' + (major ? 44 : 48) + '" x2="220" y2="' + (major ? 56 : 54) +
        '" stroke="rgba(223,184,103,' + (major ? '0.88' : '0.42') + ')" stroke-width="' + (major ? '1.6' : '0.9') +
        '" transform="rotate(' + deg + ' 220 220)"/>';
    }
    // 8 mid-ring compass star diamonds centered on (190, 190)
    let midDiamonds = '';
    for (let i = 0; i < 8; i++) {
      const deg = i * 45;
      const big = i % 2 === 0;
      midDiamonds +=
        '<polygon points="190,' + (big ? 38 : 44) + ' ' + (big ? 195 : 193) + ',52 190,' + (big ? 62 : 58) + ' ' +
        (big ? 185 : 187) + ',52" fill="rgba(236,204,132,' + (big ? '0.86' : '0.52') + ')" transform="rotate(' + deg + ' 190 190)"/>';
    }

    const captionBlock = isBirthday
      ? '<div class="cc-bday-caption">' +
          '<div class="cc-bday-rule"></div>' +
          '<div class="cc-stagger cc-st-1 cc-bday-badge">✦ HAPPY BIRTHDAY · 瑾瑜 ✦</div>' +
          '<div class="cc-stagger cc-st-2 cc-title">CODE GEASS · C.C. COVENANT</div>' +
          '<div class="cc-stagger cc-st-3 cc-bday-wish">愿你如 C.C. 般自在永恒</div>' +
          '<div class="cc-stagger cc-st-4 cc-bday-wish cc-bday-wish-sub">岁岁自由如风 · 万事顺遂，所愿皆成</div>' +
          '<div class="cc-stagger cc-st-cta"><div class="cc-bday-cta-pill cc-cta-breathe">✦ 轻点任意处 · 缔结契约进入 ✦</div></div>' +
        '</div>'
      : '<div class="cc-bday-caption">' +
          '<div class="cc-bday-rule"></div>' +
          '<div class="cc-stagger cc-st-fast-1 cc-title">CODE GEASS · C.C. COVENANT</div>' +
          '<div class="cc-stagger cc-st-fast-2 cc-sub">' + subtitleText + '</div>' +
        '</div>';

    return (
      '<div class="cc-corners">' +
        '<div class="cc-corner cc-corner-tl">' + CORNER_FILIGREE_SVG + '</div>' +
        '<div class="cc-corner cc-corner-tr">' + CORNER_FILIGREE_SVG + '</div>' +
        '<div class="cc-corner cc-corner-bl">' + CORNER_FILIGREE_SVG + '</div>' +
        '<div class="cc-corner cc-corner-br">' + CORNER_FILIGREE_SVG + '</div>' +
      '</div>' +
      '<div class="cc-mote cc-m1"></div><div class="cc-mote cc-crimson cc-m2"></div>' +
      '<div class="cc-mote cc-m3"></div><div class="cc-mote cc-crimson cc-m4"></div>' +
      '<div class="cc-mote cc-m5"></div>' +
      '<div class="cc-stage">' +
        '<div class="cc-rev cc-rev-outer">' +
          '<svg class="cc-astrolabe-outer cc-spin-outer" viewBox="0 0 440 440" fill="none" aria-hidden="true">' +
            rayPaths +
            '<circle cx="220" cy="220" r="186" stroke="rgba(223,184,103,0.36)" stroke-width="1" stroke-dasharray="4 7"/>' +
            '<circle cx="220" cy="220" r="170" stroke="rgba(223,184,103,0.72)" stroke-width="1.25"/>' +
            ticks +
          '</svg>' +
        '</div>' +
        '<div class="cc-rev cc-rev-inner">' +
          '<svg class="cc-astrolabe-inner cc-spin-inner" viewBox="0 0 380 380" fill="none" aria-hidden="true">' +
            '<circle cx="190" cy="190" r="140" stroke="rgba(223,184,103,0.44)" stroke-width="1" stroke-dasharray="36 14 6 14"/>' +
            midDiamonds +
            '<circle cx="190" cy="190" r="112" stroke="rgba(223,184,103,0.56)" stroke-width="1" stroke-dasharray="2 8"/>' +
            '<circle cx="190" cy="190" r="98" stroke="rgba(217,56,82,0.32)" stroke-width="0.9" stroke-dasharray="18 22"/>' +
          '</svg>' +
        '</div>' +
        '<div class="cc-spark cc-s1"></div><div class="cc-spark cc-crimson cc-s2"></div>' +
        '<div class="cc-spark cc-s3"></div><div class="cc-spark cc-crimson cc-s4"></div>' +
        '<div class="cc-spark cc-s5"></div><div class="cc-spark cc-s6"></div>' +
        '<div class="cc-wave cc-wave-1"></div>' +
        '<div class="cc-wave cc-wave-2"></div>' +
        '<div class="cc-bday-pulse-loop"></div>' +
        '<div class="cc-exit-wave"></div>' +
        '<div class="cc-rev cc-rev-bird">' +
          '<div class="cc-bird-breathe">' +
            '<div class="cc-sigil-glow"></div>' +
            '<svg class="cc-sigil-svg" viewBox="0 0 240 160" fill="none" aria-hidden="true"><g fill="#D93852">' + GEASS_SIGIL_PATHS + '</g></svg>' +
          '</div>' +
        '</div>' +
      '</div>' +
      captionBlock
    );
  }

  const RELIC_CSS = `
#${RELIC_BTN_ID} {
  position: fixed;
  left: 8px;
  bottom: 92px;
  width: 36px;
  height: 36px;
  z-index: 45;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 0;
  border-radius: 8px;
  background: transparent;
  border: 1px solid transparent;
  box-shadow: none;
  color: var(--color-text-tertiary, rgba(255, 255, 255, 0.50));
  cursor: pointer;
  transition: color 0.16s ease, background-color 0.16s ease;
}
html[data-theme="light"] #${RELIC_BTN_ID} { color: var(--color-text-tertiary, rgba(26, 28, 31, 0.50)); }
#${RELIC_BTN_ID}:hover { background-color: rgba(223, 184, 103, 0.10); color: #d93852; }
html[data-theme="light"] #${RELIC_BTN_ID}:hover { background-color: rgba(169, 129, 49, 0.11); color: #c42842; }
#${RELIC_BTN_ID}:active { transform: scale(0.95); }
#${RELIC_BTN_ID} svg { width: 19px; height: 13px; display: block; }

/* Pixel-exact symmetric Flexbox top-bar Geass plaque (left/right padding 100% equal!) */
#${PLAQUE_BTN_ID} {
  position: fixed;
  top: 4px;
  left: 50%;
  transform: translateX(-50%);
  height: 28px;
  padding: 0 16px;
  z-index: 60;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border-radius: 999px;
  background: transparent;
  border: 1px solid transparent;
  cursor: pointer;
  user-select: none;
  -webkit-app-region: no-drag;
  transition: background-color 0.18s ease, border-color 0.18s ease, transform 0.14s ease;
}
#${PLAQUE_BTN_ID} .cc-plaque-bird {
  width: 17px;
  height: 11px;
  flex-shrink: 0;
  color: #d93852;
  opacity: 0.82;
  display: block;
  transition: opacity 0.18s ease, transform 0.18s ease;
}
html[data-theme="light"] #${PLAQUE_BTN_ID} .cc-plaque-bird { color: #c42842; }
#${PLAQUE_BTN_ID} .cc-plaque-text {
  font-family: "Georgia", "Times New Roman", serif;
  font-size: 10px;
  letter-spacing: 0.24em;
  padding-right: 0;
  color: var(--cc-plaque-ink, rgba(223, 184, 103, 0.68));
  white-space: nowrap;
  line-height: 1;
  transition: color 0.18s ease;
}
#${PLAQUE_BTN_ID}:hover {
  background-color: rgba(223, 184, 103, 0.09);
  border-color: rgba(223, 184, 103, 0.26);
}
html[data-theme="light"] #${PLAQUE_BTN_ID}:hover {
  background-color: rgba(169, 129, 49, 0.09);
  border-color: rgba(169, 129, 49, 0.28);
}
#${PLAQUE_BTN_ID}:hover .cc-plaque-bird {
  opacity: 1;
  transform: scale(1.09);
}
#${PLAQUE_BTN_ID}:hover .cc-plaque-text {
  color: #e8cf90;
}
html[data-theme="light"] #${PLAQUE_BTN_ID}:hover .cc-plaque-text {
  color: #876216;
}
#${PLAQUE_BTN_ID}:active {
  transform: translateX(-50%) scale(0.97);
}

/* Pre-mounted compositor-thread GPU pulse host (zero DOM creation, 120fps via WAAPI) */
#${PULSE_HOST_ID} {
  position: fixed;
  left: 0;
  top: 0;
  width: 140px;
  height: 140px;
  pointer-events: none;
  z-index: 99990;
  display: flex;
  align-items: center;
  justify-content: center;
  contain: layout style;
  opacity: 0;
  transform: translate3d(-9999px, -9999px, 0);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${PULSE_HOST_ID} .cc-pulse-ring {
  position: absolute;
  width: 120px;
  height: 120px;
  border-radius: 50%;
  border: 1.5px solid rgba(217, 56, 82, 0.90);
  opacity: 0;
  transform: translate3d(0, 0, 0) scale(0.18);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${PULSE_HOST_ID} .cc-pulse-glow {
  position: absolute;
  width: 72px;
  height: 72px;
  border-radius: 50%;
  background: radial-gradient(circle, rgba(217, 56, 82, 0.42) 0%, rgba(217, 56, 82, 0.14) 45%, transparent 72%);
  opacity: 0;
  transform: translate3d(0, 0, 0) scale(0.5);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
#${PULSE_HOST_ID} .cc-pulse-bird {
  position: relative;
  width: 30px;
  height: 20px;
  color: #d93852;
  opacity: 0;
  transform: translate3d(0, 2px, 0) scale(0.84);
  will-change: transform, opacity;
  backface-visibility: hidden;
}
`;

  function notifyCeremonyState(active) {
    if (typeof window.__ccNotifyCeremonyState === 'function') {
      try { window.__ccNotifyCeremonyState(Boolean(active)); } catch {}
    }
  }

  function waitForSmoothPlayback(isCancelled, onReady, timers) {
    const startAt = performance.now();
    let lastTs = 0;
    let steadyCount = 0;
    let done = false;

    const finish = () => {
      if (done || isCancelled()) return;
      done = true;
      onReady();
    };

    timers.push(setTimeout(finish, 1350));

    const tick = (ts) => {
      if (done || isCancelled()) return;
      const elapsed = ts - startAt;
      const appReady = Boolean(document.querySelector('[data-composer-body], main')) || elapsed >= 950;
      if (lastTs > 0 && appReady) {
        const dt = ts - lastTs;
        if (dt <= 24) {
          steadyCount++;
          if (steadyCount >= 3) {
            finish();
            return;
          }
        } else {
          steadyCount = 0;
        }
      }
      lastTs = ts;
      requestAnimationFrame(tick);
    };

    requestAnimationFrame(tick);
  }

  function showBirthdayStage(startHidden, onFinish, initialTheme) {
    if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      if (typeof onFinish === 'function') onFinish();
      return { intro: 'skipped-reduced-motion' };
    }
    notifyCeremonyState(true);
    const head = document.head || document.documentElement;
    const mountNode = document.body || document.documentElement;
    const oldOverlay = document.getElementById(INTRO_OVERLAY_ID);
    if (oldOverlay) oldOverlay.remove();
    const oldStyle = document.getElementById(INTRO_STYLE_ID);
    if (oldStyle) oldStyle.remove();

    const styleEl = document.createElement('style');
    styleEl.id = INTRO_STYLE_ID;
    styleEl.textContent = buildCeremonyCss(startHidden);
    head.appendChild(styleEl);

    const overlay = document.createElement('div');
    overlay.id = INTRO_OVERLAY_ID;
    overlay.classList.add('cc-cinematic', 'cc-bday');
    if (initialTheme === 'light' || initialTheme === 'dark') {
      overlay.setAttribute('data-target-mode', initialTheme);
    }
    overlay.innerHTML = buildCinematicCeremonyHtml(true, '');
    mountNode.appendChild(overlay);

    const mountedAt = performance.now();
    let closing = false;
    let cleaned = false;
    const timers = [];

    const cleanup = () => {
      if (cleaned) return;
      cleaned = true;
      timers.forEach(clearTimeout);
      document.removeEventListener('keydown', onExitKey, true);
      overlay.remove();
      styleEl.remove();
      notifyCeremonyState(false);
      if (typeof onFinish === 'function') onFinish();
    };

    const triggerExit = () => {
      if (closing || cleaned) return;
      // Guard against accidental instant double-click within first 420ms
      if (performance.now() - mountedAt < 420) return;
      closing = true;
      overlay.classList.add('cc-bday-closing');
      timers.push(setTimeout(() => {
        if (!cleaned) overlay.classList.add('cc-intro-out');
      }, 110));
      timers.push(setTimeout(cleanup, 680));
    };

    const onExitKey = (e) => {
      if (e.key === 'Enter' || e.key === ' ' || e.key === 'Escape') {
        e.preventDefault();
        e.stopPropagation();
        triggerExit();
      }
    };

    overlay.addEventListener('click', triggerExit);
    document.addEventListener('keydown', onExitKey, true);

    const beginPlay = () => {
      if (cleaned) return;
      if (startHidden) {
        requestAnimationFrame(() => {
          if (cleaned) return;
          overlay.classList.add('cc-curtain-in');
          timers.push(setTimeout(() => {
            requestAnimationFrame(() => {
              if (!cleaned) overlay.classList.add('cc-playing');
            });
          }, 260));
        });
      } else {
        waitForSmoothPlayback(() => cleaned, () => {
          if (!cleaned) overlay.classList.add('cc-playing');
        }, timers);
      }
    };

    if (document.visibilityState === 'visible') {
      beginPlay();
    } else {
      const onVis = () => {
        if (document.visibilityState === 'visible') {
          document.removeEventListener('visibilitychange', onVis);
          beginPlay();
        }
      };
      document.addEventListener('visibilitychange', onVis);
      timers.push(setTimeout(beginPlay, 1800));
    }
    return { intro: 'birthday-started' };
  }

  function mountRelics(initialTheme) {
    if (typeof window.__ccGeassRelicsCleanup === 'function') {
      try { window.__ccGeassRelicsCleanup(); } catch {}
    }

    const head = document.head || document.documentElement;
    let st = document.getElementById(RELIC_STYLE_ID);
    if (!st) {
      st = document.createElement('style');
      st.id = RELIC_STYLE_ID;
      head.appendChild(st);
    }
    st.textContent = RELIC_CSS;

    const mountNode = document.body || document.documentElement;

    let btn = document.getElementById(RELIC_BTN_ID);
    if (btn) btn.remove();
    btn = document.createElement('button');
    btn.id = RELIC_BTN_ID;
    btn.type = 'button';
    btn.innerHTML = '<svg viewBox="0 0 240 160" fill="currentColor" aria-hidden="true">' + GEASS_SIGIL_PATHS + '</svg>';
    mountNode.appendChild(btn);

    let plaqueBtn = document.getElementById(PLAQUE_BTN_ID);
    if (plaqueBtn) plaqueBtn.remove();
    plaqueBtn = document.createElement('button');
    plaqueBtn.id = PLAQUE_BTN_ID;
    plaqueBtn.type = 'button';
    plaqueBtn.setAttribute('aria-label', '重温瑾瑜的生日契约仪式');
    plaqueBtn.innerHTML =
      '<svg class="cc-plaque-bird" viewBox="0 0 240 160" fill="currentColor" aria-hidden="true">' + GEASS_SIGIL_PATHS + '</svg>' +
      '<span class="cc-plaque-text">CODE GEASS · C.C. COVENANT</span>';
    mountNode.appendChild(plaqueBtn);
    document.documentElement.setAttribute('data-cc-plaque', 'mounted');

    let pulseHost = document.getElementById(PULSE_HOST_ID);
    if (pulseHost) pulseHost.remove();
    pulseHost = document.createElement('div');
    pulseHost.id = PULSE_HOST_ID;
    pulseHost.setAttribute('aria-hidden', 'true');
    pulseHost.innerHTML =
      '<div class="cc-pulse-ring"></div>' +
      '<div class="cc-pulse-glow"></div>' +
      '<svg class="cc-pulse-bird" viewBox="0 0 240 160" fill="currentColor">' + GEASS_SIGIL_PATHS + '</svg>';
    mountNode.appendChild(pulseHost);
    const pulseRingEl = pulseHost.querySelector('.cc-pulse-ring');
    const pulseGlowEl = pulseHost.querySelector('.cc-pulse-glow');
    const pulseBirdEl = pulseHost.querySelector('.cc-pulse-bird');

    let predecodeTimer = 0;
    let predecoded = false;
    let ceremonyActive = false;

    const runPredecodeNow = () => {
      if (predecoded || ceremonyActive) return;
      predecoded = true;
      const decodeWork = () => {
        try {
          const rootCs = getComputedStyle(document.documentElement);
          for (const varName of ['--codedrobe-image-daylight', '--codedrobe-image-night']) {
            const raw = rootCs.getPropertyValue(varName).trim();
            const m = raw.match(/^url\(["']?(data:[^"')]+)["']?\)$/);
            if (m && m[1]) {
              const img = new Image();
              img.src = m[1];
              if (img.decode) img.decode().catch(() => {});
            }
          }
        } catch {}
      };
      if (typeof window.requestIdleCallback === 'function') {
        window.requestIdleCallback(decodeWork, { timeout: 1500 });
      } else {
        decodeWork();
      }
    };

    const schedulePredecode = (delayMs) => {
      clearTimeout(predecodeTimer);
      if (predecoded || ceremonyActive) return;
      predecodeTimer = setTimeout(runPredecodeNow, delayMs);
    };
    schedulePredecode(2400);

    const getCurrentMode = () => {
      const attr = document.documentElement.getAttribute('data-theme');
      if (attr === 'light' || attr === 'dark') return attr;
      return window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
    };

    const syncBtnTooltip = () => {
      const mode = getCurrentMode();
      btn.removeAttribute('title');
      btn.setAttribute('aria-label', mode === 'dark' ? '切换到白昼模式' : '切换到暗夜模式');
    };
    syncBtnTooltip();

    const getSystemMode = () => {
      try {
        const v = window.electronBridge && typeof window.electronBridge.getSystemThemeVariant === 'function'
          ? window.electronBridge.getSystemThemeVariant()
          : null;
        if (v === 'light' || v === 'dark') return v;
      } catch {}
      return window.matchMedia && window.matchMedia('(prefers-color-scheme: light)').matches ? 'light' : 'dark';
    };

    let lastSystemMode = getSystemMode();
    let ignoreSystemUntil = 0;

    const syncNativeWindowTheme = (nextMode, fromSystem) => {
      try {
        const appSt = window.__ccAppSettings;
        if (!appSt || typeof appSt.write !== 'function') return;
        const desired = fromSystem ? 'system' : nextMode;
        if (!fromSystem) ignoreSystemUntil = Date.now() + 1500;
        Promise.resolve(appSt.write('appearanceTheme', desired)).catch(() => {});
      } catch {}
    };

    const applyThemeMode = (nextMode, fromSystem) => {
      const html = document.documentElement;
      html.setAttribute('data-theme', nextMode);
      html.style.colorScheme = nextMode;
      syncNativeWindowTheme(nextMode, Boolean(fromSystem));
      syncBtnTooltip();
    };

    let bootThemeObs = null;
    let bootThemeTimer = 0;
    let bootReapplying = false;
    const cancelBootThemeGuard = () => {
      if (bootThemeTimer) {
        clearTimeout(bootThemeTimer);
        bootThemeTimer = 0;
      }
      if (bootThemeObs) {
        try { bootThemeObs.disconnect(); } catch {}
        bootThemeObs = null;
      }
    };

    if (initialTheme === 'light' || initialTheme === 'dark') {
      applyThemeMode(initialTheme, false);
      ignoreSystemUntil = Math.max(ignoreSystemUntil, Date.now() + 2600);
      bootThemeObs = new MutationObserver(() => {
        if (bootReapplying) return;
        if (document.documentElement.getAttribute('data-theme') !== initialTheme) {
          bootReapplying = true;
          try {
            applyThemeMode(initialTheme, false);
            ignoreSystemUntil = Math.max(ignoreSystemUntil, Date.now() + 2600);
          } finally {
            bootReapplying = false;
          }
        }
      });
      bootThemeObs.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
      bootThemeTimer = setTimeout(cancelBootThemeGuard, 2600);
    }

    const transitionCss = buildCeremonyCss(true);
    const darkHtml = buildCinematicCeremonyHtml(false, 'NIGHT MODE · 暗夜模式');
    const lightHtml = buildCinematicCeremonyHtml(false, 'DAYLIGHT MODE · 白昼模式');

    let isTransitioning = false;
    const playTransitionAndSwitch = (nextMode) => {
      if (isTransitioning) return;
      if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
        applyThemeMode(nextMode, false);
        return;
      }
      isTransitioning = true;
      notifyCeremonyState(true);

      const oldOverlay = document.getElementById(INTRO_OVERLAY_ID);
      if (oldOverlay) oldOverlay.remove();
      const oldStyle = document.getElementById(INTRO_STYLE_ID);
      if (oldStyle) oldStyle.remove();

      const styleEl = document.createElement('style');
      styleEl.id = INTRO_STYLE_ID;
      styleEl.textContent = transitionCss;
      head.appendChild(styleEl);

      const overlay = document.createElement('div');
      overlay.id = INTRO_OVERLAY_ID;
      overlay.classList.add('cc-cinematic');
      overlay.setAttribute('data-target-mode', nextMode);
      overlay.innerHTML = nextMode === 'dark' ? darkHtml : lightHtml;
      mountNode.appendChild(overlay);

      let switched = false;
      const ensureSwitched = () => {
        if (switched) return;
        switched = true;
        applyThemeMode(nextMode, false);
      };

      let cleaned = false;
      const timers = [];
      const cleanup = () => {
        if (cleaned) return;
        cleaned = true;
        timers.forEach(clearTimeout);
        ensureSwitched();
        overlay.remove();
        styleEl.remove();
        isTransitioning = false;
        notifyCeremonyState(false);
      };

      overlay.addEventListener('click', () => {
        ensureSwitched();
        overlay.classList.add('cc-bday-closing', 'cc-intro-out');
        timers.push(setTimeout(cleanup, 280));
      }, { once: true });

      timers.push(setTimeout(cleanup, 4000));

      requestAnimationFrame(() => {
        if (cleaned) return;
        overlay.classList.add('cc-curtain-in');
        timers.push(setTimeout(() => {
          if (cleaned) return;
          ensureSwitched();
          void document.documentElement.offsetHeight;
          requestAnimationFrame(() => {
            requestAnimationFrame(() => {
              if (cleaned) return;
              overlay.classList.add('cc-playing');
              timers.push(setTimeout(() => {
                if (!cleaned) overlay.classList.add('cc-bday-closing');
              }, 2220));
              timers.push(setTimeout(() => {
                if (!cleaned) overlay.classList.add('cc-intro-out');
              }, 2340));
              timers.push(setTimeout(cleanup, 2940));
            });
          });
        }, 270));
      });
    };

    const playBirthdayReplay = () => {
      if (isTransitioning) return;
      isTransitioning = true;
      showBirthdayStage(true, () => {
        isTransitioning = false;
      });
    };

    // Strict precedence: check xhigh/ultra/max BEFORE high/medium/low!
    const EFFORT_KEYWORDS = [
      ['ultra', 6], ['超级', 6],
      ['max', 5], ['极限', 5], ['极端', 5],
      ['xhigh', 4], ['extra high', 4], ['extra_high', 4], ['extra-high', 4], ['超高', 4], ['极高', 4],
      ['high', 3], ['extended', 3], ['深度', 3], ['扩展', 3], ['高', 3],
      ['medium', 2], ['standard', 2], ['中等', 2], ['标准', 2], ['中', 2],
      ['none', 1], ['minimal', 1], ['low', 1], ['light', 1], ['极低', 1], ['轻度', 1], ['轻', 1], ['低', 1], ['无', 1]
    ];

    const mapEffortTextToTier = (raw) => {
      if (!raw) return 0;
      const s = String(raw).trim().toLowerCase();
      if (!s) return 0;
      for (const pair of EFFORT_KEYWORDS) {
        if (s === pair[0] || s.includes(pair[0])) return pair[1];
      }
      return 0;
    };

    const resolveSliderTier = (root, dropdown) => {
      if (!root) return 1;
      if (root.getAttribute('data-highlighted') === 'true') return 6;

      const scope = dropdown || root.closest('.ModelPickerDropdownContent-BBm8p1') || root.parentElement;
      if (scope) {
        const viewLbl = scope.querySelector('.ViewToggleEffortLabel-mpNoee');
        if (viewLbl) {
          if (viewLbl.getAttribute('data-maximum') === 'true') return 6;
          const byViewLbl = mapEffortTextToTier(viewLbl.textContent);
          if (byViewLbl > 0) return byViewLbl;
        }

        const fittedList = scope.querySelectorAll('.FittedEffort-azuwm7');
        let bestVisible = null;
        let bestOp = 0.25;
        for (let i = 0; i < fittedList.length; i++) {
          const el = fittedList[i];
          const cs = getComputedStyle(el);
          const op = parseFloat(cs.opacity || '0');
          if (op > bestOp) {
            bestOp = op;
            bestVisible = el;
          }
        }
        if (bestVisible) {
          const attrEffort = bestVisible.getAttribute('data-reasoning-effort');
          const byAttr = mapEffortTextToTier(attrEffort);
          if (byAttr > 0) return byAttr;
          const byText = mapEffortTextToTier(bestVisible.textContent);
          if (byText > 0) return byText;
        }
      }

      const sliderInput = root.querySelector('[role="slider"], input[type="range"]');
      if (sliderInput) {
        const byValueText = mapEffortTextToTier(sliderInput.getAttribute('aria-valuetext'));
        if (byValueText > 0) return byValueText;
        const vNow = parseFloat(sliderInput.getAttribute('aria-valuenow'));
        const vMin = parseFloat(sliderInput.getAttribute('aria-valuemin'));
        const vMax = parseFloat(sliderInput.getAttribute('aria-valuemax'));
        if (Number.isFinite(vNow) && Number.isFinite(vMin) && Number.isFinite(vMax) && vMax > vMin) {
          if (vMin === 0 && vMax === 5) {
            return Math.min(6, Math.max(1, Math.round(vNow) + 1));
          }
          const ratio = (vNow - vMin) / (vMax - vMin);
          if (ratio <= 0.08) return 1;
          if (ratio <= 0.34) return 2;
          if (ratio <= 0.62) return 3;
          if (ratio <= 0.86) return 4;
          return 5;
        }
      }

      const triggerBtn = document.querySelector('button[data-composer-navigation-target="reasoning"]');
      if (triggerBtn) {
        const bySelected = mapEffortTextToTier(triggerBtn.getAttribute('data-selected-reasoning-effort'));
        if (bySelected > 0) return bySelected;
      }

      const ticks = root.querySelectorAll('.Tick-pg_l_t');
      if (ticks.length > 0) {
        let selectedCount = 0;
        for (let i = 0; i < ticks.length; i++) {
          if (ticks[i].getAttribute('data-selected') === 'true') selectedCount++;
        }
        if (ticks.length === 6) {
          return Math.min(6, Math.max(1, selectedCount));
        }
        const ratio = selectedCount / ticks.length;
        if (ratio <= 0.20) return 1;
        if (ratio <= 0.44) return 2;
        if (ratio <= 0.68) return 3;
        if (ratio <= 0.88) return 4;
        return 5;
      }

      return 1;
    };

    const SPARK_VECTORS = [
      [-4, -27], [14, -23], [26, -12], [29, 4], [20, 20],
      [6, 28], [-11, 26], [-25, 16], [-29, -1], [-20, -20]
    ];

    const ensureSliderOverlays = (root) => {
      const range = root.querySelector('.Range-CJS9gM');
      if (range && !range.querySelector('.cc-effort-motes')) {
        const motes = document.createElement('span');
        motes.className = 'cc-effort-motes';
        motes.setAttribute('aria-hidden', 'true');
        let html = '';
        for (let i = 1; i <= 10; i++) html += '<span class="cc-em cc-em-' + i + '"></span>';
        motes.innerHTML = html;
        range.appendChild(motes);
      }

      const thumbScale = root.querySelector('.ThumbScale-Hvw8Fr');
      if (thumbScale && !thumbScale.querySelector('.cc-effort-snap-burst')) {
        const burst = document.createElement('span');
        burst.className = 'cc-effort-snap-burst';
        burst.setAttribute('aria-hidden', 'true');
        let bHtml = '';
        for (let i = 1; i <= 10; i++) bHtml += '<span class="cc-sb cc-sb-' + i + '"></span>';
        burst.innerHTML = bHtml;
        thumbScale.appendChild(burst);
      }
    };

    const fireTierSnapBurst = (root, tier) => {
      if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
      if (tier < 2 || tier > 5) return; // Tier 6 Ultra uses Codex's native 16-spark Burst-YTjw0q
      const host = root.querySelector('.ThumbScale-Hvw8Fr .cc-effort-snap-burst');
      if (!host) return;
      const sparks = host.children;
      const count = tier === 2 ? 3 : (tier === 3 ? 5 : (tier === 4 ? 7 : 10));
      const scaleDist = tier === 2 ? 0.48 : (tier === 3 ? 0.64 : (tier === 4 ? 0.80 : 0.96));
      const peakOp = tier === 2 ? 0.56 : (tier === 3 ? 0.70 : (tier === 4 ? 0.82 : 0.94));
      const dur = tier === 2 ? 410 : (tier === 3 ? 460 : (tier === 4 ? 500 : 540));

      for (let i = 0; i < sparks.length; i++) {
        const sp = sparks[i];
        if (i >= count || typeof sp.animate !== 'function') continue;
        const vec = SPARK_VECTORS[i % SPARK_VECTORS.length];
        const tx = Math.round(vec[0] * scaleDist);
        const ty = Math.round(vec[1] * scaleDist);
        try {
          if (sp.__ccBurstAnim) sp.__ccBurstAnim.cancel();
          sp.__ccBurstAnim = sp.animate(
            [
              { opacity: 0, transform: 'translate3d(-50%, -50%, 0) scale(0.28)' },
              { opacity: peakOp, transform: 'translate3d(-50%, -50%, 0) scale(1.18)', offset: 0.22 },
              { opacity: 0, transform: 'translate3d(calc(-50% + ' + tx + 'px), calc(-50% + ' + ty + 'px), 0) scale(0.45)' }
            ],
            {
              duration: dur,
              delay: (i % 3) * 14,
              easing: 'cubic-bezier(0.22, 1, 0.36, 1)',
              fill: 'both'
            }
          );
        } catch {}
      }
    };

    const sliderPrevTier = new WeakMap();
    const observedSliders = new WeakSet();
    let effortSyncRaf = 0;

    const syncTriggerEffortTiers = () => {
      const reasonBtns = document.querySelectorAll('button[data-composer-navigation-target="reasoning"]');
      for (let i = 0; i < reasonBtns.length; i++) {
        const b = reasonBtns[i];
        const sel = b.getAttribute('data-selected-reasoning-effort');
        const t = mapEffortTextToTier(sel);
        if (t > 0) {
          const ts = String(t);
          if (b.getAttribute('data-cc-trigger-tier') !== ts) b.setAttribute('data-cc-trigger-tier', ts);
          const inlineSpan = b.querySelector('.ModelPickerTriggerLabel-xR9gDc > span:last-child');
          if (inlineSpan && inlineSpan.getAttribute('data-cc-trigger-tier') !== ts) {
            inlineSpan.setAttribute('data-cc-trigger-tier', ts);
          }
        } else {
          b.removeAttribute('data-cc-trigger-tier');
        }
      }

      const layersList = document.querySelectorAll('.ModelPickerTriggerEffortLayers-NpVbKj');
      for (let i = 0; i < layersList.length; i++) {
        const layers = layersList[i];
        const items = layers.querySelectorAll('.ModelPickerTriggerEffortText-A0zjPh');
        let activeTier = 0;
        let bestOp = 0.25;
        for (let j = 0; j < items.length; j++) {
          const item = items[j];
          const isMax = item.getAttribute('data-max-effort') === 'true';
          let t = isMax ? 6 : mapEffortTextToTier(item.textContent);
          if (t > 0) item.setAttribute('data-cc-trigger-tier', String(t));
          const op = parseFloat(getComputedStyle(item).opacity || '0');
          if (op > bestOp) {
            bestOp = op;
            activeTier = t;
          }
        }
        const labelBtn = layers.closest('button') || layers.closest('.ModelPickerTriggerEffortLabel-xGzgW7');
        if (labelBtn) {
          if (activeTier > 0) labelBtn.setAttribute('data-cc-trigger-tier', String(activeTier));
          else labelBtn.removeAttribute('data-cc-trigger-tier');
        }
      }
    };

    const syncEffortSlidersNow = () => {
      effortSyncRaf = 0;
      const sliders = document.querySelectorAll('.Root-MhaajB');
      for (let i = 0; i < sliders.length; i++) {
        const root = sliders[i];
        const dropdown = root.closest('.ModelPickerDropdownContent-BBm8p1');
        ensureSliderOverlays(root);

        if (!observedSliders.has(root)) {
          observedSliders.add(root);
          const onInteract = () => scheduleEffortSync();
          root.addEventListener('pointerdown', onInteract, true);
          root.addEventListener('pointermove', onInteract, true);
          root.addEventListener('pointerup', onInteract, true);
          root.addEventListener('input', onInteract, true);
          root.addEventListener('click', onInteract, true);
          root.addEventListener('keydown', onInteract, true);
        }

        const tier = resolveSliderTier(root, dropdown);
        const prev = sliderPrevTier.has(root) ? sliderPrevTier.get(root) : tier;
        const tierStr = String(tier);
        if (root.getAttribute('data-cc-effort-tier') !== tierStr) {
          root.setAttribute('data-cc-effort-tier', tierStr);
        }
        if (dropdown && dropdown.getAttribute('data-cc-effort-tier') !== tierStr) {
          dropdown.setAttribute('data-cc-effort-tier', tierStr);
        }
        if (sliderPrevTier.has(root) && tier > prev) {
          fireTierSnapBurst(root, tier);
        }
        sliderPrevTier.set(root, tier);
      }
      syncTriggerEffortTiers();
    };

    let currentDropdownEl = null;
    let currentTriggerEl = null;

    const dropdownObs = new MutationObserver(() => {
      if (!ceremonyActive) scheduleEffortSync();
    });
    const triggerObs = new MutationObserver(() => {
      if (!ceremonyActive) scheduleEffortSync();
    });

    const rebindScopedObservers = () => {
      const dd = document.querySelector('.ModelPickerDropdownContent-BBm8p1');
      if (dd !== currentDropdownEl) {
        try { dropdownObs.disconnect(); } catch {}
        currentDropdownEl = dd;
        if (dd) {
          dropdownObs.observe(dd, {
            childList: true,
            subtree: true,
            characterData: true,
            attributes: true,
            attributeFilter: ['data-highlighted', 'data-selected', 'aria-valuenow', 'aria-valuetext', 'data-maximum', 'data-reasoning-effort']
          });
        }
      }

      const trig = document.querySelector('button[data-composer-navigation-target="reasoning"]');
      if (trig !== currentTriggerEl) {
        try { triggerObs.disconnect(); } catch {}
        currentTriggerEl = trig;
        if (trig) {
          triggerObs.observe(trig, {
            attributes: true,
            attributeFilter: ['data-selected-reasoning-effort', 'aria-expanded', 'data-state']
          });
        }
      }
    };

    const scheduleEffortSync = () => {
      if (ceremonyActive || effortSyncRaf) return;
      effortSyncRaf = requestAnimationFrame(() => {
        rebindScopedObservers();
        syncEffortSlidersNow();
      });
    };

    // Lightweight direct-child observer on body ONLY (never subtree, never attributes) for Radix portals
    const bodyPortalObs = new MutationObserver(() => {
      if (!ceremonyActive) scheduleEffortSync();
    });
    if (document.body) {
      bodyPortalObs.observe(document.body, { childList: true });
    }

    const composerRebindTimer = setInterval(() => {
      if (ceremonyActive) return;
      const trig = document.querySelector('button[data-composer-navigation-target="reasoning"]');
      const dd = document.querySelector('.ModelPickerDropdownContent-BBm8p1');
      if (trig !== currentTriggerEl || dd !== currentDropdownEl) {
        scheduleEffortSync();
      }
    }, 900);

    const onEffortDocInteract = (e) => {
      if (ceremonyActive) return;
      const t = e.target && e.target.closest
        ? e.target.closest('button[data-composer-navigation-target="reasoning"], .ModelPickerDropdownContent-BBm8p1')
        : null;
      if (t) scheduleEffortSync();
    };
    document.addEventListener('pointerdown', onEffortDocInteract, true);
    document.addEventListener('click', onEffortDocInteract, true);

    window.__ccNotifyCeremonyState = (active) => {
      ceremonyActive = Boolean(active);
      if (ceremonyActive) {
        clearTimeout(predecodeTimer);
        if (effortSyncRaf) {
          cancelAnimationFrame(effortSyncRaf);
          effortSyncRaf = 0;
        }
      } else {
        schedulePredecode(700);
        scheduleEffortSync();
      }
    };

    scheduleEffortSync();

    const onToggleClick = () => {
      cancelBootThemeGuard();
      const nextMode = getCurrentMode() === 'dark' ? 'light' : 'dark';
      playTransitionAndSwitch(nextMode);
    };

    btn.addEventListener('click', onToggleClick);
    plaqueBtn.addEventListener('click', playBirthdayReplay);

    let unsubNativeSystemTheme = null;
    try {
      if (window.electronBridge && typeof window.electronBridge.subscribeToSystemThemeVariant === 'function') {
        unsubNativeSystemTheme = window.electronBridge.subscribeToSystemThemeVariant((variant) => {
          if (Date.now() < ignoreSystemUntil) {
            if (variant === 'light' || variant === 'dark') lastSystemMode = variant;
            return;
          }
          if ((variant === 'light' || variant === 'dark') && variant !== lastSystemMode) {
            lastSystemMode = variant;
            applyThemeMode(variant, true);
          }
        });
      }
    } catch {}

    let activePulseAnims = [];
    let pulseHideTimer = 0;
    const cancelPulseAnims = () => {
      clearTimeout(pulseHideTimer);
      for (const a of activePulseAnims) {
        try { a.cancel(); } catch {}
      }
      activePulseAnims = [];
    };

    const emitPulseAt = (cx, cy) => {
      if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) return;
      cancelPulseAnims();
      const tx = Math.round(cx - 70);
      const ty = Math.round(cy - 70);
      pulseHost.style.transform = 'translate3d(' + tx + 'px, ' + ty + 'px, 0)';
      pulseHost.style.opacity = '1';

      const easing = 'cubic-bezier(0.16, 1, 0.3, 1)';
      if (typeof pulseRingEl.animate === 'function') {
        activePulseAnims = [
          pulseRingEl.animate(
            [
              { opacity: 0.90, transform: 'translate3d(0, 0, 0) scale(0.18)' },
              { opacity: 0.52, transform: 'translate3d(0, 0, 0) scale(0.68)', offset: 0.45 },
              { opacity: 0,    transform: 'translate3d(0, 0, 0) scale(1.02)' }
            ],
            { duration: 640, easing, fill: 'forwards' }
          ),
          pulseGlowEl.animate(
            [
              { opacity: 0.85, transform: 'translate3d(0, 0, 0) scale(0.45)' },
              { opacity: 0.65, transform: 'translate3d(0, 0, 0) scale(1.00)', offset: 0.35 },
              { opacity: 0,    transform: 'translate3d(0, 0, 0) scale(1.38)' }
            ],
            { duration: 600, easing, fill: 'forwards' }
          ),
          pulseBirdEl.animate(
            [
              { opacity: 0.96, transform: 'translate3d(0, 3px, 0) scale(0.84)' },
              { opacity: 0.92, transform: 'translate3d(0, -7px, 0) scale(1.10)', offset: 0.42 },
              { opacity: 0,    transform: 'translate3d(0, -18px, 0) scale(1.22)' }
            ],
            { duration: 620, easing, fill: 'forwards' }
          )
        ];
        pulseHideTimer = setTimeout(() => {
          pulseHost.style.opacity = '0';
          pulseHost.style.transform = 'translate3d(-9999px, -9999px, 0)';
        }, 680);
      }
    };

    let lastPulseAt = 0;
    const emitGeassPulse = (composerEl) => {
      const now = performance.now();
      if (now - lastPulseAt < 340) return;
      lastPulseAt = now;
      requestAnimationFrame(() => {
        requestAnimationFrame(() => {
          const target = (composerEl && composerEl.isConnected) ? composerEl : document.querySelector('[data-composer-body]');
          if (!target) return;
          const r = target.getBoundingClientRect();
          if (r.width <= 0 || r.height <= 0) return;
          emitPulseAt(r.left + r.width / 2, r.top);
        });
      });
    };

    const onKeyDown = (e) => {
      if (e.key !== 'Enter' || e.shiftKey || e.ctrlKey || e.altKey || e.metaKey || e.isComposing) return;
      const ed = e.target && e.target.closest ? e.target.closest('[data-codex-composer="true"]') : null;
      if (!ed) return;
      if ((ed.textContent || '').trim().length === 0) return;
      emitGeassPulse(ed.closest('[data-composer-body]'));
    };

    const onClick = (e) => {
      const submitBtn = e.target && e.target.closest ? e.target.closest('[data-composer-body] button[type="submit"]') : null;
      if (submitBtn && !submitBtn.disabled) {
        emitGeassPulse(submitBtn.closest('[data-composer-body]'));
      }
    };

    document.addEventListener('keydown', onKeyDown, true);
    document.addEventListener('click', onClick, true);

    window.__ccGeassRelicsCleanup = () => {
      clearTimeout(predecodeTimer);
      clearInterval(composerRebindTimer);
      cancelBootThemeGuard();
      cancelPulseAnims();
      if (effortSyncRaf) cancelAnimationFrame(effortSyncRaf);
      try { bodyPortalObs.disconnect(); } catch {}
      try { dropdownObs.disconnect(); } catch {}
      try { triggerObs.disconnect(); } catch {}
      document.removeEventListener('pointerdown', onEffortDocInteract, true);
      document.removeEventListener('click', onEffortDocInteract, true);
      document.removeEventListener('keydown', onKeyDown, true);
      document.removeEventListener('click', onClick, true);
      window.__ccNotifyCeremonyState = null;
      if (typeof unsubNativeSystemTheme === 'function') {
        try { unsubNativeSystemTheme(); } catch {}
      }
      document.documentElement.removeAttribute('data-cc-plaque');
      for (const id of [INTRO_OVERLAY_ID, INTRO_STYLE_ID, RELIC_BTN_ID, PLAQUE_BTN_ID, PULSE_HOST_ID, RELIC_STYLE_ID]) {
        const el = document.getElementById(id);
        if (el) el.remove();
      }
      window.__ccGeassRelicsCleanup = null;
    };

    return { relics: 'mounted', mode: getCurrentMode() };
  }

  function playLaunchIntro(forceBirthday, initialTheme) {
    if (window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      return { intro: 'skipped-reduced-motion' };
    }
    let isBday = Boolean(forceBirthday);
    try {
      if (!isBday && !localStorage.getItem(BDAY_SEEN_KEY)) {
        isBday = true;
      }
      if (isBday) {
        localStorage.setItem(BDAY_SEEN_KEY, '1');
      }
    } catch {}

    if (isBday) {
      return showBirthdayStage(false, null, initialTheme);
    }

    notifyCeremonyState(true);
    const head = document.head || document.documentElement;
    const mountNode = document.body || document.documentElement;
    const oldOverlay = document.getElementById(INTRO_OVERLAY_ID);
    if (oldOverlay) oldOverlay.remove();
    const oldStyle = document.getElementById(INTRO_STYLE_ID);
    if (oldStyle) oldStyle.remove();

    const styleEl = document.createElement('style');
    styleEl.id = INTRO_STYLE_ID;
    styleEl.textContent = buildCeremonyCss(false);
    head.appendChild(styleEl);

    const overlay = document.createElement('div');
    overlay.id = INTRO_OVERLAY_ID;
    overlay.classList.add('cc-cinematic');
    if (initialTheme === 'light' || initialTheme === 'dark') {
      overlay.setAttribute('data-target-mode', initialTheme);
    }
    overlay.innerHTML = buildCinematicCeremonyHtml(false, 'MAHJONG SOUL EDITION');
    mountNode.appendChild(overlay);

    let cleaned = false;
    const timers = [];
    const cleanup = () => {
      if (cleaned) return;
      cleaned = true;
      timers.forEach(clearTimeout);
      overlay.remove();
      styleEl.remove();
      notifyCeremonyState(false);
    };
    overlay.addEventListener('click', () => {
      overlay.classList.add('cc-bday-closing', 'cc-intro-out');
      timers.push(setTimeout(cleanup, 280));
    }, { once: true });

    let started = false;
    const startCeremony = () => {
      if (started || cleaned) return;
      started = true;
      waitForSmoothPlayback(() => cleaned, () => {
        if (cleaned) return;
        overlay.classList.add('cc-playing');
        timers.push(setTimeout(() => {
          if (!cleaned) overlay.classList.add('cc-bday-closing');
        }, 2280));
        timers.push(setTimeout(() => {
          if (!cleaned) overlay.classList.add('cc-intro-out');
        }, 2400));
        timers.push(setTimeout(cleanup, 3000));
      }, timers);
    };

    if (document.visibilityState === 'visible') {
      startCeremony();
    } else {
      const onVis = () => {
        if (document.visibilityState === 'visible') {
          document.removeEventListener('visibilitychange', onVis);
          startCeremony();
        }
      };
      document.addEventListener('visibilitychange', onVis);
      timers.push(setTimeout(startCeremony, 1800));
    }
    return { intro: 'started' };
  }

  window.__ccApplyCovenant = (assetsCss, skinCss, options) => {
    const opts = options || {};
    const head = document.head || document.documentElement;
    let assetsEl = document.getElementById(ASSETS_STYLE_ID);
    if (!assetsEl) {
      assetsEl = document.createElement('style');
      assetsEl.id = ASSETS_STYLE_ID;
      assetsEl.textContent = assetsCss;
      head.appendChild(assetsEl);
    } else if (assetsEl.textContent.length !== assetsCss.length) {
      assetsEl.textContent = assetsCss;
    }

    let skinEl = document.getElementById(SKIN_STYLE_ID);
    if (!skinEl) {
      skinEl = document.createElement('style');
      skinEl.id = SKIN_STYLE_ID;
      head.appendChild(skinEl);
    }
    skinEl.textContent = skinCss;

    const initialTheme = (opts.initialTheme === 'light' || opts.initialTheme === 'dark') ? opts.initialTheme : null;
    const relicRes = mountRelics(initialTheme);
    let introRes = null;
    if (opts.playIntro) {
      introRes = playLaunchIntro(Boolean(opts.forceBirthday), initialTheme);
    }
    return {
      injected: true,
      assetsLength: assetsEl.textContent.length,
      skinLength: skinEl.textContent.length,
      relics: relicRes.relics,
      intro: introRes ? introRes.intro : null
    };
  };

  window.__ccRestoreCovenant = () => {
    let count = 0;
    if (typeof window.__ccGeassRelicsCleanup === 'function') {
      try { window.__ccGeassRelicsCleanup(); count++; } catch {}
    }
    document.documentElement.removeAttribute('data-cc-plaque');
    for (const id of [ASSETS_STYLE_ID, SKIN_STYLE_ID, INTRO_OVERLAY_ID, INTRO_STYLE_ID, RELIC_BTN_ID, PLAQUE_BTN_ID, PULSE_HOST_ID, RELIC_STYLE_ID]) {
      const el = document.getElementById(id);
      if (el) { el.remove(); count++; }
    }
    return { restored: count > 0, removedCount: count };
  };
})();
