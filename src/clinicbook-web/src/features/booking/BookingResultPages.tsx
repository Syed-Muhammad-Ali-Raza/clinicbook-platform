import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';

import { Alert, LoadingState, PageHeader } from '../../components/ui';
import { appointmentsApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { formatDateTimeUtc } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

export function BookingSuccessPage() {
  const appointmentsQuery = useQuery({
    queryKey: queryKeys.appointments,
    queryFn: () => appointmentsApi.listMine(1, 5),
    refetchInterval: 15_000
  });

  return (
    <main className="container narrow">
      <PageHeader
        title="Payment submitted"
        description="Your appointment is confirmed only after our payment provider verifies the transaction."
      />
      <Alert tone="success" title="Thank you">
        We’ll show the confirmed appointment here as soon as the webhook is processed. You can also
        check your email for updates.
      </Alert>

      {appointmentsQuery.isPending && <LoadingState label="Checking appointment status…" />}
      {appointmentsQuery.isError && (
        <Alert tone="error">{getErrorMessage(appointmentsQuery.error)}</Alert>
      )}
      {appointmentsQuery.data?.items.length ? (
        <section className="card" aria-labelledby="recent-appointments-heading">
          <h2 id="recent-appointments-heading">Recent appointments</h2>
          <ul className="plain-list">
            {appointmentsQuery.data.items.map((appointment) => (
              <li key={appointment.id}>
                <Link to={`/appointments/${appointment.id}`}>
                  {formatDateTimeUtc(appointment.startUtc)} · {appointment.status}
                </Link>
              </li>
            ))}
          </ul>
        </section>
      ) : null}
      <div className="form-links">
        <Link to="/appointments">View all appointments</Link>
      </div>
    </main>
  );
}

export function BookingCancelledPage() {
  return (
    <main className="container narrow">
      <PageHeader title="Payment cancelled" description="No charge was made for this booking." />
      <Alert tone="info" title="You can try again">
        The temporary slot hold will expire automatically. Return to the provider to choose another
        time.
      </Alert>
      <div className="form-links">
        <Link to="/providers">Find another provider</Link>
      </div>
    </main>
  );
}
