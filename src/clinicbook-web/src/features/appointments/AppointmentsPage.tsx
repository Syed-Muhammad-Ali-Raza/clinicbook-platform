import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router-dom';

import {
  Alert,
  EmptyState,
  LoadingState,
  PageHeader,
  Pagination,
  StatusBadge
} from '../../components/ui';
import { appointmentsApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { formatDateTimeUtc, formatMoney } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

export function AppointmentsPage() {
  const [page, setPage] = useState(1);
  const appointmentsQuery = useQuery({
    queryKey: [...queryKeys.appointments, page],
    queryFn: () => appointmentsApi.listMine(page, 20)
  });

  return (
    <main className="container">
      <PageHeader
        title="My appointments"
        description="Review upcoming and past appointments."
        actions={
          <Link className="button button-primary" to="/providers">
            Book another
          </Link>
        }
      />

      {appointmentsQuery.isPending && <LoadingState label="Loading appointments…" />}
      {appointmentsQuery.isError && (
        <Alert tone="error">{getErrorMessage(appointmentsQuery.error)}</Alert>
      )}
      {appointmentsQuery.data?.items.length === 0 && (
        <EmptyState title="No appointments yet">
          <Link to="/providers">Find a provider</Link> to book your first visit.
        </EmptyState>
      )}

      {appointmentsQuery.data && appointmentsQuery.data.items.length > 0 && (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">When</th>
                <th scope="col">Provider</th>
                <th scope="col">Status</th>
                <th scope="col">Price</th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {appointmentsQuery.data.items.map((appointment) => (
                <tr key={appointment.id}>
                  <td>{formatDateTimeUtc(appointment.startUtc)}</td>
                  <td className="muted">{appointment.providerId.slice(0, 8)}…</td>
                  <td>
                    <StatusBadge status={appointment.status} />
                  </td>
                  <td>{formatMoney(appointment.priceMinor, appointment.currencyCode)}</td>
                  <td>
                    <Link to={`/appointments/${appointment.id}`}>Details</Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination
            page={page}
            pageSize={20}
            totalCount={appointmentsQuery.data.totalCount}
            onPageChange={setPage}
          />
        </div>
      )}
    </main>
  );
}
