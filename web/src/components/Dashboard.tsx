import { useState } from "react";
import {
  CartesianGrid,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import {
  formatChange,
  formatPeriod,
  formatValue,
  presetRange,
  type Range,
  type WeeklyRow,
} from "../api";

type Props = {
  rows: WeeklyRow[];
  range: Range;
  onRangeChange: (range: Range) => void;
  loading: boolean;
};

function Dashboard({ rows, range, onRangeChange, loading }: Props) {
  // Draft custom dates; only applied when the user presses Apply.
  const [customFrom, setCustomFrom] = useState(range.from ?? "");
  const [customTo, setCustomTo] = useState(range.to ?? "");
  const customInvalid = !!customFrom && !!customTo && customFrom > customTo;

  const latest = rows.at(-1);
  const values = rows.map((r) => r.value);
  const high = rows.length ? rows[values.indexOf(Math.max(...values))] : undefined;
  const low = rows.length ? rows[values.indexOf(Math.min(...values))] : undefined;

  return (
    <section className="dashboard">
      <div className="range-bar">
        <div className="presets" role="group" aria-label="Date range">
          {(["3M", "6M", "1Y", "5Y", "All"] as const).map((p) => (
            <button
              key={p}
              type="button"
              className={range.preset === p ? "active" : ""}
              onClick={() => onRangeChange(presetRange(p))}
            >
              {p}
            </button>
          ))}
        </div>

        <form
          className="custom-range"
          onSubmit={(e) => {
            e.preventDefault();
            if (customInvalid) return;
            onRangeChange({
              preset: "Custom",
              from: customFrom || undefined,
              to: customTo || undefined,
            });
          }}
        >
          <label>
            From
            <input type="date" value={customFrom} onChange={(e) => setCustomFrom(e.target.value)} />
          </label>
          <label>
            To
            <input type="date" value={customTo} onChange={(e) => setCustomTo(e.target.value)} />
          </label>
          <button type="submit" className={range.preset === "Custom" ? "active" : ""} disabled={customInvalid}>
            Apply
          </button>
          {customInvalid && <span className="error">From must be on or before To</span>}
        </form>
      </div>

      <div className="tiles">
        <Tile label="Latest" value={latest ? formatValue(latest.value) : "—"} sub={latest && formatPeriod(latest.period)} />
        <Tile
          label="Weekly change"
          value={latest ? formatChange(latest.change) : "—"}
          sub="vs. prior week"
          tone={latest?.change == null ? undefined : latest.change >= 0 ? "up" : "down"}
        />
        <Tile label="Range high" value={high ? formatValue(high.value) : "—"} sub={high && formatPeriod(high.period)} />
        <Tile label="Range low" value={low ? formatValue(low.value) : "—"} sub={low && formatPeriod(low.period)} />
      </div>

      <div className={`chart ${loading ? "is-loading" : ""}`}>
        {rows.length === 0 && !loading ? (
          <p className="muted empty">No data for this range.</p>
        ) : (
          <ResponsiveContainer width="100%" height={320}>
            <LineChart data={rows} margin={{ top: 8, right: 16, bottom: 0, left: 8 }}>
              <CartesianGrid stroke="var(--grid)" vertical={false} />
              <XAxis
                dataKey="period"
                tickFormatter={(p: string) => formatPeriod(p).replace(/ \d+,/, "")}
                minTickGap={40}
                stroke="var(--muted)"
                tick={{ fontSize: 12 }}
              />
              <YAxis
                domain={["auto", "auto"]}
                tickFormatter={formatValue}
                width={72}
                stroke="var(--muted)"
                tick={{ fontSize: 12 }}
              />
              <Tooltip
                labelFormatter={(p) => formatPeriod(String(p))}
                formatter={(v) => [`${formatValue(Number(v))} k bbl`, "Inventory"]}
                contentStyle={{ background: "var(--surface)", border: "1px solid var(--border)", borderRadius: 8 }}
              />
              <Line type="monotone" dataKey="value" stroke="var(--accent)" strokeWidth={2} dot={false} isAnimationActive={false} />
            </LineChart>
          </ResponsiveContainer>
        )}
      </div>
      <p className="muted unit-note">Thousand barrels (k bbl)</p>
    </section>
  );
}

function Tile({ label, value, sub, tone }: { label: string; value: string; sub?: string; tone?: "up" | "down" }) {
  return (
    <div className="tile">
      <div className="tile-label">{label}</div>
      <div className={`tile-value ${tone ?? ""}`}>{value}</div>
      {sub && <div className="tile-sub muted">{sub}</div>}
    </div>
  );
}

export default Dashboard;
