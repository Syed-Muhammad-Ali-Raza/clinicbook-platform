import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';

import { Alert, EmptyState, LoadingState, PageHeader, StatusBadge } from '../../components/ui';
import { appointmentsApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { formatDateTimeUtc } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

export function PatientDashboardPage() {
  const appointmentsQuery = useQuery({
    queryKey: queryKeys.appointments,
    queryFn: () => appointmentsApi.listMine(1, 10)
  });
  const appointments = appointmentsQuery.data?.items ?? [];
  const upcoming = appointments.filter((appointment) =>
    ['Held', 'PendingPayment', 'Confirmed'].includes(appointment.status)
  );

  return (
    <main className="container">
      <PageHeader
        title="Your health dashboard"
        description="Upcoming visits, recent activity, and quick actions."
        actions={
          <Link className="button button-primary" to="/providers">
            Book an appointment
          </Link>
        }
      />

      <section className="metric-grid" aria-label="Appointment summary">
        <article className="card metric">
          <p className="metric-label">Upcoming</p>
          <p className="metric-value">{upcoming.length}</p>
        </article>
        <article className="card metric">
          <p className="metric-label">Completed</p>
          <p className="metric-value">
            {appointments.filter((appointment) => appointment.status === 'Completed').length}
          </p>
        </article>
        <article className="card metric">
          <p className="metric-label">Cancelled</p>
          <p className="metric-value">
            {appointments.filter((appointment) => appointment.status === 'Cancelled').length}
          </p>
        </article>
      </section>

      <section className="card" aria-labelledby="upcoming-heading">
        <h2 id="upcoming-heading">Upcoming appointments</h2>
        {appointmentsQuery.isPending && <LoadingState label="Loading appointments…" />}
        {appointmentsQuery.isError && (
          <Alert tone="error">{getErrorMessage(appointmentsQuery.error)}</Alert>
        )}
        {appointmentsQuery.data?.items.length === 0 && (
          <EmptyState title="Nothing scheduled">
            <Link to="/providers">Find a provider</Link> to book your first appointment.
          </EmptyState>
        )}
        {upcoming.length > 0 && (
          <ul className="plain-list">
            {upcoming.map((appointment) => (
              <li key={appointment.id}>
                <Link to={`/appointments/${appointment.id}`}>
                  {formatDateTimeUtc(appointment.startUtc)}
                </Link>{' '}
                <StatusBadge status={appointment.status} />
              </li>
            ))}
          </ul>
        )}
      </section>
    </main>
  );
}
