import React from "react";

function niceMax(value, ticks = 4) {
  const v = Math.max(1, value);
  const raw = v / ticks;
  const mag = Math.pow(10, Math.floor(Math.log10(raw)));
  const step = [1, 2, 2.5, 5, 10].map((m) => m * mag).find((s) => s >= raw) || raw;
  return { max: step * ticks, step };
}

export function BarChart({ data, height = 210, color = "#1d5546" }) {
  const W = 420, H = height, pad = { top: 24, right: 10, bottom: 34, left: 34 };
  const { max, step } = niceMax(Math.max(...data.map((d) => d.value), 0), 4);
  const plotW = W - pad.left - pad.right, plotH = H - pad.top - pad.bottom;
  const slot = plotW / Math.max(data.length, 1);
  const barW = Math.min(46, slot * 0.42);
  const ticks = Array.from({ length: 5 }, (_, i) => step * i);
  return (
    <svg className="chart-svg" viewBox={`0 0 ${W} ${H}`} role="img" aria-label="bar chart">
      {ticks.map((t) => {
        const y = pad.top + plotH - (t / max) * plotH;
        return (
          <g key={t}>
            <line x1={pad.left} x2={W - pad.right} y1={y} y2={y} stroke="#eee7d9" strokeWidth="1" />
            <text x={pad.left - 8} y={y + 4} textAnchor="end" fontSize="10.5" fill="#9a927f">{Number.isInteger(t) ? t : t.toFixed(1)}</text>
          </g>
        );
      })}
      {data.map((d, i) => {
        const cx = pad.left + slot * i + slot / 2;
        const h = Math.max(0, (d.value / max) * plotH);
        const y = pad.top + plotH - h;
        return (
          <g key={d.label}>
            {h > 0 && <rect x={cx - barW / 2} y={y} width={barW} height={h} rx="4" fill={d.color || color} />}
            <text x={cx} y={y - 6} textAnchor="middle" fontSize="11.5" fontWeight="700" fill="#26362f">{d.value}</text>
            <text x={cx} y={H - 12} textAnchor="middle" fontSize="11" fill="#7a7568">{d.label}</text>
          </g>
        );
      })}
    </svg>
  );
}

export function LineChart({ data, height = 210 }) {
  const W = 760, H = height, pad = { top: 22, right: 22, bottom: 34, left: 34 };
  const { max, step } = niceMax(Math.max(...data.map((d) => d.value), 0), 4);
  const plotW = W - pad.left - pad.right, plotH = H - pad.top - pad.bottom;
  const pts = data.map((d, i) => ({
    x: pad.left + (data.length === 1 ? plotW / 2 : (i / (data.length - 1)) * plotW),
    y: pad.top + plotH - (d.value / max) * plotH,
    ...d,
  }));
  // Smooth cubic path (Catmull-Rom style control points, clamped to the plot area)
  let path = "";
  if (pts.length) {
    path = `M ${pts[0].x} ${pts[0].y}`;
    for (let i = 0; i < pts.length - 1; i++) {
      const p0 = pts[i - 1] || pts[i], p1 = pts[i], p2 = pts[i + 1], p3 = pts[i + 2] || p2;
      const c1x = p1.x + (p2.x - p0.x) / 6, c1y = Math.min(pad.top + plotH, Math.max(pad.top, p1.y + (p2.y - p0.y) / 6));
      const c2x = p2.x - (p3.x - p1.x) / 6, c2y = Math.min(pad.top + plotH, Math.max(pad.top, p2.y - (p3.y - p1.y) / 6));
      path += ` C ${c1x} ${c1y}, ${c2x} ${c2y}, ${p2.x} ${p2.y}`;
    }
  }
  const ticks = Array.from({ length: 5 }, (_, i) => step * i);
  return (
    <svg className="chart-svg" viewBox={`0 0 ${W} ${H}`} role="img" aria-label="line chart">
      {ticks.map((t) => {
        const y = pad.top + plotH - (t / max) * plotH;
        return (
          <g key={t}>
            <line x1={pad.left} x2={W - pad.right} y1={y} y2={y} stroke="#eee7d9" strokeWidth="1" />
            <text x={pad.left - 8} y={y + 4} textAnchor="end" fontSize="10.5" fill="#9a927f">{Number.isInteger(t) ? t : t.toFixed(0)}</text>
          </g>
        );
      })}
      <path d={path} fill="none" stroke="#1d5546" strokeWidth="2.6" strokeLinecap="round" />
      {pts.map((p) => (
        <g key={p.label}>
          <circle cx={p.x} cy={p.y} r="4.2" fill="#c9973f" stroke="#fff" strokeWidth="1.4" />
          <text x={p.x} y={H - 12} textAnchor="middle" fontSize="10.5" fill="#7a7568">{p.label}</text>
        </g>
      ))}
    </svg>
  );
}
