import { Link } from 'react-router-dom';

import { Alert, PageHeader } from '../../components/ui';

export function ForbiddenPage() {
  return (
    <main className="container narrow">
      <PageHeader
        title="Access denied"
        description="You do not have permission to view this page."
      />
      <Alert tone="error" title="403 Forbidden">
        If you believe this is a mistake, contact your clinic administrator.
      </Alert>
      <div className="form-links">
        <Link to="/">Return home</Link>
      </div>
    </main>
  );
}

export function NotFoundPage() {
  return (
    <main className="container narrow">
      <PageHeader title="Page not found" description="The page you requested does not exist." />
      <div className="form-links">
        <Link to="/providers">Find care</Link>
        <Link to="/">Return home</Link>
      </div>
    </main>
  );
}
