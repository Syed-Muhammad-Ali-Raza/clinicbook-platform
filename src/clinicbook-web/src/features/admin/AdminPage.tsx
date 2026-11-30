import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useRef, useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';

import { FormField } from '../../components/FormField';
import { Alert, EmptyState, LoadingState, PageHeader, Pagination } from '../../components/ui';
import { adminApi, catalogApi, type UpdateUserRequest } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { formatDateTimeUtc, formatMoney, formatPercent } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

const reportFilterSchema = z.object({
  clinicId: z.string(),
  fromUtc: z.string(),
  toUtc: z.string()
});

type ReportFilterValues = z.infer<typeof reportFilterSchema>;

const userUpdateSchema = z.object({
  roles: z.string().min(1, 'Select at least one role.'),
  clinicId: z.string(),
  isActive: z.boolean()
});

type UserUpdateValues = z.infer<typeof userUpdateSchema>;

const roles = ['Admin', 'ClinicManager', 'Doctor', 'Receptionist', 'Patient'];

type AdminTab = 'overview' | 'audit' | 'users';

export function AdminPage() {
  const queryClient = useQueryClient();
  const [tab, setTab] = useState<AdminTab>('overview');
  const [filters, setFilters] = useState<ReportFilterValues>({
    clinicId: '',
    fromUtc: '',
    toUtc: ''
  });
  const [auditPage, setAuditPage] = useState(1);
  const [usersPage, setUsersPage] = useState(1);

  const filterForm = useForm<ReportFilterValues>({
    resolver: zodResolver(reportFilterSchema),
    defaultValues: filters
  });

  const clinicsQuery = useQuery({
    queryKey: queryKeys.clinics,
    queryFn: () => catalogApi.listClinics()
  });
  const reportArgs = {
    clinicId: filters.clinicId || undefined,
    fromUtc: filters.fromUtc ? new Date(filters.fromUtc).toISOString() : undefined,
    toUtc: filters.toUtc ? new Date(filters.toUtc).toISOString() : undefined
  };
  const overviewQuery = useQuery({
    queryKey: [...queryKeys.adminOverview, filters],
    queryFn: () => adminApi.getOverview(reportArgs.fromUtc, reportArgs.toUtc, reportArgs.clinicId)
  });
  const revenueQuery = useQuery({
    queryKey: [...queryKeys.adminRevenue, filters],
    queryFn: () => adminApi.getRevenue(reportArgs.fromUtc, reportArgs.toUtc, reportArgs.clinicId)
  });
  const noShowsQuery = useQuery({
    queryKey: [...queryKeys.adminNoShows, filters],
    queryFn: () => adminApi.getNoShows(reportArgs.fromUtc, reportArgs.toUtc, reportArgs.clinicId)
  });
  const utilizationQuery = useQuery({
    queryKey: [...queryKeys.adminUtilization, filters],
    queryFn: () =>
      adminApi.getUtilization(reportArgs.fromUtc, reportArgs.toUtc, reportArgs.clinicId)
  });
  const auditQuery = useQuery({
    queryKey: [...queryKeys.auditLogs, auditPage],
    queryFn: () => adminApi.listAuditLogs({ page: auditPage, pageSize: 20 }),
    enabled: tab === 'audit'
  });
  const usersQuery = useQuery({
    queryKey: [...queryKeys.adminUsers, usersPage],
    queryFn: () => adminApi.listUsers({ page: usersPage, pageSize: 20 }),
    enabled: tab === 'users'
  });

  const userForm = useForm<UserUpdateValues>({
    resolver: zodResolver(userUpdateSchema),
    defaultValues: { roles: 'Patient', clinicId: '', isActive: true }
  });
  const editingUserId = useRef('');
  const updateUser = useMutation({
    mutationFn: ({ id, request }: { id: string; request: UpdateUserRequest }) =>
      adminApi.updateUser(id, request),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.adminUsers });
    }
  });

  const startEditUser = (
    id: string,
    currentRoles: string[],
    clinicId: string | null,
    isActive: boolean
  ) => {
    userForm.reset({
      roles: currentRoles[0] ?? 'Patient',
      clinicId: clinicId ?? '',
      isActive
    });
    userForm.setFocus('roles');
    editingUserId.current = id;
  };

  const reportError =
    overviewQuery.error ?? revenueQuery.error ?? noShowsQuery.error ?? utilizationQuery.error;

  return (
    <main className="container">
      <PageHeader
        title="Administration"
        description="Platform reports, audit trail, and user management."
      />

      <nav className="tab-list" aria-label="Administration sections">
        {(['overview', 'audit', 'users'] as const).map((item) => (
          <button
            type="button"
            key={item}
            className={tab === item ? 'tab tab-active' : 'tab'}
            aria-current={tab === item ? 'page' : undefined}
            onClick={() => setTab(item)}
          >
            {item === 'overview' ? 'Overview' : item === 'audit' ? 'Audit trail' : 'Users'}
          </button>
        ))}
      </nav>

      {tab === 'overview' && (
        <>
          <form
            className="card filter-bar"
            onSubmit={filterForm.handleSubmit((values) => {
              const normalized =
                values.fromUtc && values.toUtc && values.toUtc < values.fromUtc
                  ? { ...values, fromUtc: values.toUtc, toUtc: values.fromUtc }
                  : values;
              setFilters(normalized);
            })}
            noValidate
          >
            <FormField label="Clinic" htmlFor="admin-clinic">
              <select id="admin-clinic" {...filterForm.register('clinicId')}>
                <option value="">All clinics</option>
                {clinicsQuery.data?.items.map((clinic) => (
                  <option key={clinic.id} value={clinic.id}>
                    {clinic.name}
                  </option>
                ))}
              </select>
            </FormField>
            <FormField label="From" htmlFor="admin-from">
              <input id="admin-from" type="date" {...filterForm.register('fromUtc')} />
            </FormField>
            <FormField label="To" htmlFor="admin-to">
              <input id="admin-to" type="date" {...filterForm.register('toUtc')} />
            </FormField>
            <button className="button button-primary" type="submit">
              Apply filters
            </button>
          </form>

          {reportError && <Alert tone="error">{getErrorMessage(reportError)}</Alert>}

          <section className="metric-grid" aria-label="Key metrics">
            <article className="card metric">
              <p className="metric-label">Bookings</p>
              <p className="metric-value">{overviewQuery.data?.bookings ?? '—'}</p>
            </article>
            <article className="card metric">
              <p className="metric-label">Completed</p>
              <p className="metric-value">{overviewQuery.data?.completedAppointments ?? '—'}</p>
            </article>
            <article className="card metric">
              <p className="metric-label">Utilization</p>
              <p className="metric-value">
                {overviewQuery.data ? formatPercent(overviewQuery.data.utilizationPercent) : '—'}
              </p>
            </article>
            <article className="card metric">
              <p className="metric-label">No-show rate</p>
              <p className="metric-value">
                {overviewQuery.data ? formatPercent(overviewQuery.data.noShowRatePercent) : '—'}
              </p>
            </article>
          </section>

          <div className="detail-layout">
            <section className="card" aria-labelledby="revenue-heading">
              <h2 id="revenue-heading">Revenue</h2>
              {revenueQuery.isPending && <LoadingState label="Loading revenue…" />}
              {revenueQuery.data?.totalsByCurrency.length === 0 && (
                <p>No payments in this window.</p>
              )}
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Currency</th>
                    <th scope="col">Gross</th>
                    <th scope="col">Refunded</th>
                    <th scope="col">Net</th>
                  </tr>
                </thead>
                <tbody>
                  {revenueQuery.data?.totalsByCurrency.map((money) => (
                    <tr key={money.currencyCode}>
                      <td>{money.currencyCode}</td>
                      <td>{formatMoney(money.grossMinor, money.currencyCode)}</td>
                      <td>{formatMoney(money.refundedMinor, money.currencyCode)}</td>
                      <td>{formatMoney(money.netMinor, money.currencyCode)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </section>

            <section className="card" aria-labelledby="reports-heading">
              <h2 id="reports-heading">Quality metrics</h2>
              {noShowsQuery.isPending && <LoadingState label="Loading metrics…" />}
              <dl className="definition-list">
                <div>
                  <dt>Completed visits</dt>
                  <dd>{noShowsQuery.data?.completed ?? '—'}</dd>
                </div>
                <div>
                  <dt>No-shows</dt>
                  <dd>{noShowsQuery.data?.noShows ?? '—'}</dd>
                </div>
                <div>
                  <dt>No-show rate</dt>
                  <dd>
                    {noShowsQuery.data ? formatPercent(noShowsQuery.data.noShowRatePercent) : '—'}
                  </dd>
                </div>
                <div>
                  <dt>Booked minutes</dt>
                  <dd>{utilizationQuery.data?.bookedMinutes ?? '—'}</dd>
                </div>
                <div>
                  <dt>Available minutes</dt>
                  <dd>{utilizationQuery.data?.availableMinutes ?? '—'}</dd>
                </div>
                <div>
                  <dt>Utilization</dt>
                  <dd>
                    {utilizationQuery.data
                      ? formatPercent(utilizationQuery.data.utilizationPercent)
                      : '—'}
                  </dd>
                </div>
              </dl>
            </section>
          </div>
        </>
      )}

      {tab === 'audit' && (
        <section className="card" aria-labelledby="audit-heading">
          <h2 id="audit-heading">Audit trail</h2>
          {auditQuery.isPending && <LoadingState label="Loading audit logs…" />}
          {auditQuery.isError && <Alert tone="error">{getErrorMessage(auditQuery.error)}</Alert>}
          {auditQuery.data?.items.length === 0 && <EmptyState title="No audit entries" />}
          {auditQuery.data && auditQuery.data.items.length > 0 && (
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">When</th>
                    <th scope="col">Action</th>
                    <th scope="col">Entity</th>
                    <th scope="col">Outcome</th>
                    <th scope="col">User</th>
                  </tr>
                </thead>
                <tbody>
                  {auditQuery.data.items.map((entry) => (
                    <tr key={entry.id}>
                      <td>{formatDateTimeUtc(entry.occurredAtUtc)}</td>
                      <td>{entry.action}</td>
                      <td>{entry.entityType ?? '—'}</td>
                      <td>{entry.outcome}</td>
                      <td>{entry.userId?.slice(0, 8) ?? 'System'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
              <Pagination
                page={auditPage}
                pageSize={20}
                totalCount={auditQuery.data.totalCount}
                onPageChange={setAuditPage}
              />
            </div>
          )}
        </section>
      )}

      {tab === 'users' && (
        <section className="card" aria-labelledby="users-heading">
          <h2 id="users-heading">Users</h2>
          {usersQuery.isPending && <LoadingState label="Loading users…" />}
          {usersQuery.isError && <Alert tone="error">{getErrorMessage(usersQuery.error)}</Alert>}
          {usersQuery.data?.items.length === 0 && <EmptyState title="No users found" />}
          {usersQuery.data && usersQuery.data.items.length > 0 && (
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Email</th>
                    <th scope="col">Roles</th>
                    <th scope="col">Clinic</th>
                    <th scope="col">Status</th>
                    <th scope="col">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {usersQuery.data.items.map((user) => (
                    <tr key={user.id}>
                      <td>{user.email}</td>
                      <td>{user.roles.join(', ')}</td>
                      <td>{user.clinicId?.slice(0, 8) ?? 'Global'}</td>
                      <td>{user.isActive ? 'Active' : 'Disabled'}</td>
                      <td>
                        <button
                          className="link-button"
                          type="button"
                          onClick={() =>
                            startEditUser(user.id, user.roles, user.clinicId ?? null, user.isActive)
                          }
                        >
                          Edit
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              <Pagination
                page={usersPage}
                pageSize={20}
                totalCount={usersQuery.data.totalCount}
                onPageChange={setUsersPage}
              />
            </div>
          )}

          <form
            className="form-stack admin-user-form"
            onSubmit={userForm.handleSubmit((values) => {
              if (!editingUserId.current) {
                return;
              }
              updateUser.mutate({
                id: editingUserId.current,
                request: {
                  roles: [values.roles],
                  clinicId: values.clinicId || null,
                  isActive: values.isActive
                }
              });
            })}
            noValidate
          >
            <h3>Edit selected user</h3>
            <div className="form-grid">
              <FormField
                label="Role"
                htmlFor="edit-user-role"
                error={userForm.formState.errors.roles?.message}
              >
                <select id="edit-user-role" {...userForm.register('roles')}>
                  {roles.map((role) => (
                    <option key={role} value={role}>
                      {role}
                    </option>
                  ))}
                </select>
              </FormField>
              <FormField label="Clinic id" htmlFor="edit-user-clinic">
                <input id="edit-user-clinic" {...userForm.register('clinicId')} />
              </FormField>
            </div>
            <label className="checkbox-field" htmlFor="edit-user-active">
              <input id="edit-user-active" type="checkbox" {...userForm.register('isActive')} />
              Active account
            </label>
            {updateUser.isError && <Alert tone="error">{getErrorMessage(updateUser.error)}</Alert>}
            {updateUser.isSuccess && <Alert tone="success">User updated.</Alert>}
            <button className="button button-primary" type="submit" disabled={updateUser.isPending}>
              Save user
            </button>
          </form>
        </section>
      )}
    </main>
  );
}
