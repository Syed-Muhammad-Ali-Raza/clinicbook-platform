import { Link } from 'react-router-dom';

import { useAuth } from '../../lib/api/useAuth';

export function HomePage() {
  const { status } = useAuth();

  return (
    <main>
      <section className="hero">
        <div className="container hero-inner">
          <div>
            <p className="eyebrow">Care, scheduled clearly</p>
            <h1>Find the right clinician. Book with confidence.</h1>
            <p className="hero-copy">
              Search trusted providers, see live availability, and reserve an appointment in a few
              secure steps. Your records and reminders stay in one place.
            </p>
            <div className="hero-actions">
              <Link className="button button-primary" to="/providers">
                Find a provider
              </Link>
              {status !== 'authenticated' && (
                <Link className="button button-secondary" to="/register">
                  Create an account
                </Link>
              )}
            </div>
          </div>
          <div className="hero-card" aria-label="Booking highlights">
            <h2>Designed around safety</h2>
            <ul>
              <li>HttpOnly cookie sessions with rotating refresh tokens</li>
              <li>Real-time availability with conflict protection</li>
              <li>Encrypted clinical notes and access-controlled files</li>
              <li>Automated reminders and a full audit trail</li>
            </ul>
          </div>
        </div>
      </section>

      <section className="container feature-grid" aria-label="Platform features">
        <article className="card">
          <h2>For patients</h2>
          <p>
            Search by specialty or clinic, compare service durations and prices, and pay securely.
          </p>
        </article>
        <article className="card">
          <h2>For clinicians</h2>
          <p>Manage weekly schedules, time off, and appointments from a single dashboard.</p>
        </article>
        <article className="card">
          <h2>For administrators</h2>
          <p>
            Monitor revenue, utilization, no-shows, and sensitive activity with detailed reports.
          </p>
        </article>
      </section>
    </main>
  );
}
