import { useEffect, useState } from "react";
import { fetchWeekly, presetRange, withChanges, type Range, type WeeklyRow } from "./api";
import Dashboard from "./components/Dashboard";
import InventoryTable from "./components/InventoryTable";

/** "YYYY-MM-DD" shifted by a number of days. */
function shiftDate(date: string, days: number): string {
  const d = new Date(`${date}T00:00:00Z`);
  d.setUTCDate(d.getUTCDate() + days);
  return d.toISOString().slice(0, 10);
}

function App() {
  const [range, setRange] = useState<Range>(() => presetRange("1Y"));
  const [rows, setRows] = useState<WeeklyRow[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    async function load() {
      setLoading(true);
      setError(null);
      try {
        // Ask for one extra week before `from` so the first row in range has a change.
        const fetchFrom = range.from ? shiftDate(range.from, -7) : undefined;
        const all = withChanges(await fetchWeekly(fetchFrom, range.to));
        const inRange = range.from ? all.filter((r) => r.period >= range.from!) : all;
        if (!cancelled) setRows(inRange);
      } catch (err) {
        if (!cancelled) setError(err instanceof Error ? err.message : String(err));
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    load();
    return () => {
      cancelled = true;
    };
  }, [range.from, range.to]);

  return (
    <main className="page">
      <header className="page-header">
        <h1>U.S. Crude Oil Inventories</h1>
        <p className="muted">Weekly commercial stocks excluding SPR (EIA series WCESTUS1)</p>
      </header>

      <Dashboard rows={rows} range={range} onRangeChange={setRange} loading={loading} />

      {error && <p className="error">Could not load data: {error}</p>}

      <InventoryTable rows={rows} />
    </main>
  );
}

export default App;
