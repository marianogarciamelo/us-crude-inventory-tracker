import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type { Range, WeeklyRow } from "../api";
import { sampleRows } from "../test/fixtures";
import Dashboard from "./Dashboard";

function setup(props: { rows?: WeeklyRow[]; range?: Range; loading?: boolean } = {}) {
  const onRangeChange = vi.fn();
  const utils = render(
    <Dashboard
      rows={props.rows ?? sampleRows}
      range={props.range ?? { preset: "1Y", from: "2025-12-22" }}
      onRangeChange={onRangeChange}
      loading={props.loading ?? false}
    />,
  );
  return { ...utils, onRangeChange, user: userEvent.setup() };
}

/** The tile whose label is `label`. */
const tile = (label: string) => screen.getByText(label).closest(".tile") as HTMLElement;
const tileValue = (label: string) => tile(label).querySelector(".tile-value")!;

describe("Dashboard tiles", () => {
  it("shows the latest week's value and date", () => {
    setup();

    expect(tileValue("Latest")).toHaveTextContent("412,517");
    expect(tile("Latest")).toHaveTextContent("Oct 16, 2026");
  });

  it("shows the latest weekly change, coloured down for a draw", () => {
    setup();

    expect(tileValue("Weekly change")).toHaveTextContent("−3,060");
    expect(tileValue("Weekly change")).toHaveClass("down");
  });

  it("colours a build up", () => {
    setup({ rows: sampleRows.slice(0, 2) }); // latest is Oct 2: +2,680

    expect(tileValue("Weekly change")).toHaveTextContent("+2,680");
    expect(tileValue("Weekly change")).toHaveClass("up");
  });

  it("does not colour the change when there is only one week", () => {
    setup({ rows: sampleRows.slice(0, 1) });

    expect(tileValue("Weekly change")).toHaveTextContent("—");
    expect(tileValue("Weekly change")).not.toHaveClass("up");
    expect(tileValue("Weekly change")).not.toHaveClass("down");
  });

  it("shows the high and low of the range with their dates", () => {
    setup();

    expect(tileValue("Range high")).toHaveTextContent("430,000");
    expect(tile("Range high")).toHaveTextContent("Oct 2, 2026");
    expect(tileValue("Range low")).toHaveTextContent("412,517");
    expect(tile("Range low")).toHaveTextContent("Oct 16, 2026");
  });

  it("shows dashes in every tile when there is no data", () => {
    setup({ rows: [] });

    for (const label of ["Latest", "Weekly change", "Range high", "Range low"]) {
      expect(tileValue(label)).toHaveTextContent("—");
    }
  });
});

describe("Dashboard chart area", () => {
  it("plots every row", () => {
    setup();

    expect(screen.getByTestId("line-chart")).toHaveAttribute("data-points", "4");
  });

  it("shows an empty message when loaded with no rows", () => {
    setup({ rows: [] });

    expect(screen.getByText("No data for this range.")).toBeInTheDocument();
    expect(screen.queryByTestId("line-chart")).not.toBeInTheDocument();
  });

  it("does not claim there is no data while still loading", () => {
    const { container } = setup({ rows: [], loading: true });

    expect(screen.queryByText("No data for this range.")).not.toBeInTheDocument();
    expect(container.querySelector(".chart")).toHaveClass("is-loading");
  });
});

describe("Dashboard preset buttons", () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ["Date"] });
    vi.setSystemTime(new Date("2026-12-22T15:00:00Z"));
  });
  afterEach(() => vi.useRealTimers());

  it("marks the current preset active", () => {
    setup({ range: { preset: "6M", from: "2026-06-22" } });

    expect(screen.getByRole("button", { name: "6M" })).toHaveClass("active");
    expect(screen.getByRole("button", { name: "1Y" })).not.toHaveClass("active");
  });

  it.each([
    ["3M", { preset: "3M", from: "2026-09-22" }],
    ["5Y", { preset: "5Y", from: "2021-12-22" }],
    ["All", { preset: "All" }],
  ])("%s asks for that range", async (name, expected) => {
    const { user, onRangeChange } = setup();

    await user.click(screen.getByRole("button", { name }));

    expect(onRangeChange).toHaveBeenCalledExactlyOnceWith(expected);
  });
});

describe("Dashboard custom range", () => {
  it("starts the date inputs from the current range", () => {
    setup({ range: { preset: "Custom", from: "2026-01-01", to: "2026-06-30" } });

    expect(screen.getByLabelText("From")).toHaveValue("2026-01-01");
    expect(screen.getByLabelText("To")).toHaveValue("2026-06-30");
    expect(screen.getByRole("button", { name: "Apply" })).toHaveClass("active");
  });

  it("applies a custom range only when Apply is pressed", async () => {
    const { user, onRangeChange } = setup();

    await user.clear(screen.getByLabelText("From"));
    await user.type(screen.getByLabelText("From"), "2026-01-01");
    await user.type(screen.getByLabelText("To"), "2026-03-31");
    expect(onRangeChange).not.toHaveBeenCalled();

    await user.click(screen.getByRole("button", { name: "Apply" }));

    expect(onRangeChange).toHaveBeenCalledExactlyOnceWith({
      preset: "Custom",
      from: "2026-01-01",
      to: "2026-03-31",
    });
  });

  it("treats a blank date as unbounded", async () => {
    const { user, onRangeChange } = setup();

    await user.clear(screen.getByLabelText("From"));
    await user.type(screen.getByLabelText("To"), "2026-03-31");
    await user.click(screen.getByRole("button", { name: "Apply" }));

    expect(onRangeChange).toHaveBeenCalledExactlyOnceWith({ preset: "Custom", from: undefined, to: "2026-03-31" });
  });

  it("blocks From after To with a message", async () => {
    const { user, onRangeChange } = setup();

    await user.clear(screen.getByLabelText("From"));
    await user.type(screen.getByLabelText("From"), "2026-05-01");
    await user.type(screen.getByLabelText("To"), "2026-04-01");

    expect(screen.getByText("From must be on or before To")).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Apply" })).toBeDisabled();

    await user.type(screen.getByLabelText("To"), "{Enter}"); // submit via keyboard is blocked too
    expect(onRangeChange).not.toHaveBeenCalled();
  });

  it("allows From equal to To", async () => {
    const { user, onRangeChange } = setup();

    await user.clear(screen.getByLabelText("From"));
    await user.type(screen.getByLabelText("From"), "2026-04-01");
    await user.type(screen.getByLabelText("To"), "2026-04-01");
    await user.click(screen.getByRole("button", { name: "Apply" }));

    expect(screen.queryByText("From must be on or before To")).not.toBeInTheDocument();
    expect(onRangeChange).toHaveBeenCalledOnce();
  });
});
