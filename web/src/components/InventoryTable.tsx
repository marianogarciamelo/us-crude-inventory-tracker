import { formatChange, formatPeriod, formatValue, type WeeklyRow } from "../api";

/** Same rows as the chart, newest first, in a scrollable box. */
function InventoryTable({ rows }: { rows: WeeklyRow[] }) {
  const newestFirst = [...rows].reverse();

  return (
    <section className="table-section">
      <h2>
        Weekly data <span className="muted">({rows.length} weeks)</span>
      </h2>
      <div className="table-scroll">
        <table>
          <thead>
            <tr>
              <th>Week</th>
              <th className="num">Inventory (k bbl)</th>
              <th className="num">Weekly change</th>
            </tr>
          </thead>
          <tbody>
            {newestFirst.map((r) => (
              <tr key={r.period}>
                <td>{formatPeriod(r.period)}</td>
                <td className="num">{formatValue(r.value)}</td>
                <td className={`num ${r.change == null ? "" : r.change >= 0 ? "up" : "down"}`}>
                  {formatChange(r.change)}
                </td>
              </tr>
            ))}
            {newestFirst.length === 0 && (
              <tr>
                <td colSpan={3} className="muted empty">
                  No data for this range.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>
    </section>
  );
}

export default InventoryTable;
