import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom';

import { useAuth } from '../lib/api/useAuth';

export function Layout() {
  const { user, status, logout, hasRole } = useAuth();
  const navigate = useNavigate();

  const handleLogout = async () => {
    await logout();
    navigate('/');
  };

  return (
    <div className="app-shell">
      <a className="skip-link" href="#main-content">
        Skip to main content
      </a>
      <header className="site-header">
        <div className="header-inner">
          <Link className="brand" to="/" aria-label="ClinicBook home">
            Clinic<span>Book</span>
          </Link>
          <button className="nav-toggle" type="button" aria-label="Menu" hidden>
            Menu
          </button>
          <nav className="site-nav" aria-label="Primary navigation">
            <NavLink to="/">Home</NavLink>
            <NavLink to="/providers">Find care</NavLink>
            {status === 'authenticated' && <NavLink to="/dashboard">Dashboard</NavLink>}
            {status === 'authenticated' && <NavLink to="/appointments">Appointments</NavLink>}
            {hasRole('Doctor') && <NavLink to="/doctor">My schedule</NavLink>}
            {hasRole('Admin') && <NavLink to="/admin">Admin</NavLink>}
            {status === 'authenticated' && <NavLink to="/notifications">Alerts</NavLink>}
          </nav>
          <div className="header-actions">
            {status === 'authenticated' && user ? (
              <>
                <span className="user-chip">
                  {user.firstName} {user.lastName}
                </span>
                <button type="button" className="button button-ghost" onClick={handleLogout}>
                  Sign out
                </button>
              </>
            ) : (
              <>
                <Link className="button button-ghost" to="/login">
                  Sign in
                </Link>
                <Link className="button button-primary" to="/register">
                  Register
                </Link>
              </>
            )}
          </div>
        </div>
      </header>
      <main id="main-content" tabIndex={-1}>
        <Outlet />
      </main>
      <footer className="site-footer">
        <p>ClinicBook · Secure appointment booking for modern clinics.</p>
        <nav aria-label="Footer navigation">
          <Link to="/providers">Find care</Link>
          <Link to="/appointments">My appointments</Link>
        </nav>
      </footer>
    </div>
  );
}
