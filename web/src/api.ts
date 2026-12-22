// Base URL of our own API (src/CrudeTracker.Api). CORS there allows localhost:5173.
const API_BASE = "http://localhost:5054";

/** One row as returned by GET /api/crude/weekly. */
export type Observation = {
  seriesCode: string;
  period: string; // "YYYY-MM-DD"
  value: number; // thousand barrels
};

/** An observation plus its change vs. the previous week (null for the first row). */
export type WeeklyRow = Observation & { change: number | null };

/** Fetch WCESTUS1 observations, oldest first. Omit from/to for no bound. */
export async function fetchWeekly(from?: string, to?: string): Promise<Observation[]> {
  const params = new URLSearchParams();
  if (from) params.set("from", from);
  if (to) params.set("to", to);
  const qs = params.toString();

  const res = await fetch(`${API_BASE}/api/crude/weekly${qs ? `?${qs}` : ""}`);
  if (!res.ok) {
    const body = await res.text();
    throw new Error(`API returned ${res.status}${body ? `: ${body}` : ""}`);
  }
  return res.json();
}

const numberFmt = new Intl.NumberFormat("en-US");

/** 431234 -> "431,234" (thousand barrels). */
export const formatValue = (v: number) => numberFmt.format(v);

/** -1234 -> "−1,234", 567 -> "+567". */
export const formatChange = (c: number | null) =>
  c === null ? "—" : `${c > 0 ? "+" : c < 0 ? "−" : ""}${numberFmt.format(Math.abs(c))}`;

/** "2026-12-11" -> "Dec 11, 2026" (period is a date, so format it in UTC). */
export const formatPeriod = (p: string) =>
  new Date(`${p}T00:00:00Z`).toLocaleDateString("en-US", {
    month: "short",
    day: "numeric",
    year: "numeric",
    timeZone: "UTC",
  });

/** Mirrors Core's ChangeCalculator: change = this week's value - last week's value. */
export function withChanges(rows: Observation[]): WeeklyRow[] {
  return rows.map((row, i) => ({
    ...row,
    change: i === 0 ? null : row.value - rows[i - 1].value,
  }));
}

// ---- Date range ----

export type Preset = "3M" | "6M" | "1Y" | "5Y" | "All" | "Custom";

/** Selected range. from/to are "YYYY-MM-DD"; undefined means unbounded. */
export type Range = { preset: Preset; from?: string; to?: string };

const PRESET_MONTHS: Record<Exclude<Preset, "All" | "Custom">, number> = {
  "3M": 3,
  "6M": 6,
  "1Y": 12,
  "5Y": 60,
};

/** Today's local date minus N months, clamped to month end (May 31 - 3M = Feb 28). */
function monthsAgo(months: number): string {
  const now = new Date();
  const target = new Date(now.getFullYear(), now.getMonth() - months, 1);
  const lastDay = new Date(target.getFullYear(), target.getMonth() + 1, 0).getDate();
  target.setDate(Math.min(now.getDate(), lastDay));
  // Build the string from local parts; toISOString() would convert to UTC and can shift the day.
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${target.getFullYear()}-${pad(target.getMonth() + 1)}-${pad(target.getDate())}`;
}

/** Range for a preset button: from = N months before today, no upper bound. */
export function presetRange(preset: Exclude<Preset, "Custom">): Range {
  return preset === "All" ? { preset } : { preset, from: monthsAgo(PRESET_MONTHS[preset]) };
}
