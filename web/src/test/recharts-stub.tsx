import type { ReactNode } from "react";

// Real recharts takes ~1 min to import under Vitest and can't lay out a chart in
// jsdom anyway (no sizes), so tests get these stand-ins. The chart container
// exposes how many points it was handed so tests can check what would be drawn.
export const ResponsiveContainer = ({ children }: { children: ReactNode }) => <div>{children}</div>;
export const LineChart = ({ data, children }: { data: unknown[]; children: ReactNode }) => (
  <div data-testid="line-chart" data-points={data.length}>
    {children}
  </div>
);
const Nothing = () => null;
export const CartesianGrid = Nothing;
export const Line = Nothing;
export const Tooltip = Nothing;
export const XAxis = Nothing;
export const YAxis = Nothing;
