import { KarnePage } from "../features/karne/KarnePage";
import { calendarQuarter, calendarQuarterLabel } from "../shared/time/quarter";
import { AppShell } from "./AppShell";
import { useSystemStatus } from "./use-system-status";

export function App({ now = () => new Date() }: { now?: () => Date }) {
  const { status, retry } = useSystemStatus();
  const today = now();
  return (
    <AppShell quarter={calendarQuarterLabel(today)} status={status} onRetry={retry}>
      <KarnePage loading={status === "loading"} quarter={calendarQuarter(today).quarter} />
    </AppShell>
  );
}
