import { KarnePage } from "../features/karne/KarnePage";
import { calendarQuarterLabel } from "../shared/time/quarter";
import { AppShell } from "./AppShell";
import { useSystemStatus } from "./use-system-status";

export function App({ now = () => new Date() }: { now?: () => Date }) {
  const { status, retry } = useSystemStatus();
  return (
    <AppShell quarter={calendarQuarterLabel(now())} status={status} onRetry={retry}>
      <KarnePage loading={status === "loading"} />
    </AppShell>
  );
}
