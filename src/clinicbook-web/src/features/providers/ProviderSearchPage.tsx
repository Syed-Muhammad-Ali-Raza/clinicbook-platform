import { zodResolver } from '@hookform/resolvers/zod';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { z } from 'zod';

import { FormField } from '../../components/FormField';
import { Alert, EmptyState, LoadingState, PageHeader, Pagination } from '../../components/ui';
import { catalogApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { formatMoney } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

const searchSchema = z.object({
  search: z.string().trim().max(100),
  clinicId: z.string(),
  specialtyId: z.string()
});

type SearchValues = z.infer<typeof searchSchema>;

interface Filters extends SearchValues {
  page: number;
}

export function ProviderSearchPage() {
  const [filters, setFilters] = useState<Filters>({
    search: '',
    clinicId: '',
    specialtyId: '',
    page: 1
  });

  const { register, handleSubmit } = useForm<SearchValues>({
    resolver: zodResolver(searchSchema),
    defaultValues: filters
  });

  const clinicsQuery = useQuery({
    queryKey: queryKeys.clinics,
    queryFn: () => catalogApi.listClinics()
  });
  const specialtiesQuery = useQuery({
    queryKey: queryKeys.specialties,
    queryFn: () => catalogApi.listSpecialties()
  });
  const providersQuery = useQuery({
    queryKey: [...queryKeys.providers, filters],
    queryFn: () =>
      catalogApi.listProviders({
        search: filters.search || undefined,
        clinicId: filters.clinicId || undefined,
        specialtyId: filters.specialtyId || undefined,
        page: filters.page,
        pageSize: 12
      })
  });

  const onSubmit = handleSubmit((values) => setFilters({ ...values, page: 1 }));

  return (
    <main className="container">
      <PageHeader title="Find care" description="Search providers by name, clinic, or specialty." />

      <form className="card filter-bar" onSubmit={onSubmit} noValidate>
        <FormField label="Name" htmlFor="provider-search">
          <input
            id="provider-search"
            placeholder="Doctor or clinic keyword"
            {...register('search')}
          />
        </FormField>
        <FormField label="Clinic" htmlFor="provider-clinic">
          <select id="provider-clinic" {...register('clinicId')}>
            <option value="">All clinics</option>
            {clinicsQuery.data?.items.map((clinic) => (
              <option key={clinic.id} value={clinic.id}>
                {clinic.name}
              </option>
            ))}
          </select>
        </FormField>
        <FormField label="Specialty" htmlFor="provider-specialty">
          <select id="provider-specialty" {...register('specialtyId')}>
            <option value="">All specialties</option>
            {specialtiesQuery.data?.map((specialty) => (
              <option key={specialty.id} value={specialty.id}>
                {specialty.name}
              </option>
            ))}
          </select>
        </FormField>
        <button className="button button-primary" type="submit">
          Search
        </button>
      </form>

      {providersQuery.isPending && <LoadingState label="Loading providers…" />}
      {providersQuery.isError && (
        <Alert tone="error">{getErrorMessage(providersQuery.error)}</Alert>
      )}
      {providersQuery.data?.items.length === 0 && (
        <EmptyState title="No providers found">Try broadening your search filters.</EmptyState>
      )}

      <div className="card-grid">
        {providersQuery.data?.items.map((provider) => (
          <article className="card provider-card" key={provider.id}>
            <h2>{provider.displayName}</h2>
            <p className="muted">
              {provider.specialties.length > 0
                ? provider.specialties.map((specialty) => specialty.name).join(', ')
                : 'General practice'}
            </p>
            {provider.services.some((service) => service.isActive) && (
              <p>
                From{' '}
                {formatMoney(
                  Math.min(
                    ...provider.services
                      .filter((service) => service.isActive)
                      .map((service) => service.priceMinor)
                  ),
                  provider.services[0]?.currencyCode ?? 'USD'
                )}
              </p>
            )}
            <Link className="button button-secondary" to={`/providers/${provider.id}`}>
              View availability
            </Link>
          </article>
        ))}
      </div>

      {providersQuery.data && (
        <Pagination
          page={filters.page}
          pageSize={12}
          totalCount={providersQuery.data.totalCount}
          onPageChange={(page) => setFilters((current) => ({ ...current, page }))}
        />
      )}
    </main>
  );
}
