import { render, screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { sampleRows } from "../test/fixtures";
import InventoryTable from "./InventoryTable";

const bodyRows = () => within(screen.getAllByRole("rowgroup")[1]).getAllByRole("row");

describe("InventoryTable", () => {
  it("shows the number of weeks in the heading", () => {
    render(<InventoryTable rows={sampleRows} />);

    expect(screen.getByRole("heading", { name: /weekly data/i })).toHaveTextContent("(4 weeks)");
  });

  it("lists weeks newest first", () => {
    render(<InventoryTable rows={sampleRows} />);

    expect(bodyRows().map((r) => within(r).getAllByRole("cell")[0].textContent)).toEqual([
      "Oct 16, 2026",
      "Oct 9, 2026",
      "Oct 2, 2026",
      "Sep 25, 2026",
    ]);
  });

  it("formats inventory and weekly change", () => {
    render(<InventoryTable rows={sampleRows} />);

    const [week, value, change] = within(bodyRows()[0]).getAllByRole("cell");
    expect(week).toHaveTextContent("Oct 16, 2026");
    expect(value).toHaveTextContent("412,517");
    expect(change).toHaveTextContent("−3,060");
  });

  it("colours increases up and decreases down", () => {
    render(<InventoryTable rows={sampleRows} />);

    const changeCell = (i: number) => within(bodyRows()[i]).getAllByRole("cell")[2];
    expect(changeCell(0)).toHaveClass("down"); // Oct 16: −3,060
    expect(changeCell(2)).toHaveClass("up"); // Oct 2: +2,680
  });

  it("shows a dash and no colour for the first week, which has no prior week", () => {
    render(<InventoryTable rows={sampleRows} />);

    const oldest = within(bodyRows().at(-1)!).getAllByRole("cell")[2];
    expect(oldest).toHaveTextContent("—");
    expect(oldest).not.toHaveClass("up");
    expect(oldest).not.toHaveClass("down");
  });

  it("does not reorder the rows it was given", () => {
    const rows = [...sampleRows];

    render(<InventoryTable rows={rows} />);

    expect(rows).toEqual(sampleRows);
  });

  it("shows an empty state with zero weeks", () => {
    render(<InventoryTable rows={[]} />);

    expect(screen.getByText("No data for this range.")).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: /weekly data/i })).toHaveTextContent("(0 weeks)");
  });
});
