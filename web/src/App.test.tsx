import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import App from "./App";
import type { Observation } from "./api";
import { obs } from "./test/fixtures";

const fetchMock = vi.fn<typeof fetch>();
const json = (rows: Observation[]) => new Response(JSON.stringify(rows), { status: 200 });

/** The URLSearchParams of the nth fetch call. */
const params = (n: number) => new URL(String(fetchMock.mock.calls[n][0])).searchParams;

const tableRows = () => within(screen.getAllByRole("rowgroup")[1]).getAllByRole("row");

beforeEach(() => {
  vi.useFakeTimers({ toFake: ["Date"] });
  vi.setSystemTime(new Date("2026-12-22T15:00:00Z"));
  fetchMock.mockReset();
  vi.stubGlobal("fetch", fetchMock);
});
afterEach(() => {
  vi.unstubAllGlobals();
  vi.useRealTimers();
});

describe("App", () => {
  it("loads the last year by default, asking for one extra week before it", async () => {
    fetchMock.mockResolvedValue(json([]));

    render(<App />);

    await waitFor(() => expect(fetchMock).toHaveBeenCalledOnce());
    expect(params(0).get("from")).toBe("2025-12-15"); // 1Y = 2025-12-22, minus 7 days
    expect(params(0).has("to")).toBe(false);
  });

  it("hides the extra week but uses it to give the first week a change", async () => {
    fetchMock.mockResolvedValue(
      json([obs("2025-12-19", 420000), obs("2025-12-26", 421500), obs("2026-01-02", 419000)]),
    );

    render(<App />);

    await waitFor(() => expect(tableRows()).toHaveLength(2));
    const oldest = within(tableRows().at(-1)!).getAllByRole("cell");
    expect(oldest[0]).toHaveTextContent("Dec 26, 2025");
    expect(oldest[2]).toHaveTextContent("+1,500");
    expect(screen.queryByText("Dec 19, 2025")).not.toBeInTheDocument();
  });

  it("shows the API error and an empty table when loading fails", async () => {
    fetchMock.mockResolvedValue(new Response("boom", { status: 500 }));

    render(<App />);

    expect(await screen.findByText("Could not load data: API returned 500: boom")).toBeInTheDocument();
    expect(screen.getAllByText("No data for this range.").length).toBeGreaterThan(0);
  });

  it("shows network errors too", async () => {
    fetchMock.mockRejectedValue(new TypeError("Failed to fetch"));

    render(<App />);

    expect(await screen.findByText("Could not load data: Failed to fetch")).toBeInTheDocument();
  });

  it("refetches with no bounds when All is chosen, and the first week has no change", async () => {
    fetchMock.mockResolvedValue(json([]));
    const user = userEvent.setup();
    render(<App />);
    await waitFor(() => expect(fetchMock).toHaveBeenCalledOnce());

    fetchMock.mockResolvedValue(json([obs("1982-08-20", 300000), obs("1982-08-27", 301000)]));
    await user.click(screen.getByRole("button", { name: "All" }));

    await waitFor(() => expect(tableRows()).toHaveLength(2));
    expect(params(1).toString()).toBe("");
    expect(within(tableRows().at(-1)!).getAllByRole("cell")[2]).toHaveTextContent("—");
  });

  it("sends a custom range's end date to the API", async () => {
    fetchMock.mockResolvedValue(json([]));
    const user = userEvent.setup();
    render(<App />);
    await waitFor(() => expect(fetchMock).toHaveBeenCalledOnce());

    await user.clear(screen.getByLabelText("From"));
    await user.type(screen.getByLabelText("From"), "2026-03-01");
    await user.type(screen.getByLabelText("To"), "2026-03-31");
    await user.click(screen.getByRole("button", { name: "Apply" }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2));
    expect(params(1).get("from")).toBe("2026-02-22");
    expect(params(1).get("to")).toBe("2026-03-31");
  });

  it("clears a previous error once a later load succeeds", async () => {
    fetchMock.mockResolvedValueOnce(new Response("boom", { status: 500 }));
    const user = userEvent.setup();
    render(<App />);
    await screen.findByText(/Could not load data/);

    fetchMock.mockResolvedValue(json([obs("2026-10-02", 1), obs("2026-10-09", 2)]));
    await user.click(screen.getByRole("button", { name: "3M" }));

    await waitFor(() => expect(tableRows()).toHaveLength(2));
    expect(screen.queryByText(/Could not load data/)).not.toBeInTheDocument();
  });

  it("ignores a slow response for a range the user already left", async () => {
    let resolveSlow!: (r: Response) => void;
    fetchMock.mockReturnValueOnce(new Promise((r) => (resolveSlow = r)));
    const user = userEvent.setup();
    render(<App />);

    fetchMock.mockResolvedValue(json([obs("2026-12-11", 2), obs("2026-12-18", 3)]));
    await user.click(screen.getByRole("button", { name: "3M" }));
    await waitFor(() => expect(tableRows()).toHaveLength(2));

    resolveSlow(json([obs("2026-01-02", 9), obs("2026-01-09", 9), obs("2026-01-16", 9), obs("2026-01-23", 9)]));
    await new Promise((r) => setTimeout(r, 20));

    expect(tableRows()).toHaveLength(2);
    expect(within(tableRows()[0]).getAllByRole("cell")[0]).toHaveTextContent("Dec 18, 2026");
  });
});
