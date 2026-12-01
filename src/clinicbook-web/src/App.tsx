import { QueryClientProvider } from '@tanstack/react-query';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';

import { ErrorBoundary } from './components/ErrorBoundary';
import { Layout } from './components/Layout';
import { ProtectedRoute } from './components/ProtectedRoute';
import { AppointmentsPage } from './features/appointments/AppointmentsPage';
import { AppointmentDetailPage } from './features/appointments/AppointmentDetailPage';
import { AuthProvider } from './lib/api/AuthProvider';
import { ForgotPasswordPage } from './features/auth/ForgotPasswordPage';
import { LoginPage } from './features/auth/LoginPage';
import { RegisterPage } from './features/auth/RegisterPage';
import { ResetPasswordPage } from './features/auth/ResetPasswordPage';
import { VerifyEmailPage } from './features/auth/VerifyEmailPage';
import { AdminPage } from './features/admin/AdminPage';
import { BookingCancelledPage, BookingSuccessPage } from './features/booking/BookingResultPages';
import { BookingWizardPage } from './features/booking/BookingWizardPage';
import { DoctorDashboardPage } from './features/doctor/DoctorDashboardPage';
import { HomePage } from './features/home/HomePage';
import { ForbiddenPage, NotFoundPage } from './features/misc/StaticPages';
import { NotificationsPage } from './features/notifications/NotificationsPage';
import { PatientDashboardPage } from './features/patient/PatientDashboardPage';
import { ProviderDetailPage } from './features/providers/ProviderDetailPage';
import { ProviderSearchPage } from './features/providers/ProviderSearchPage';
import { createQueryClient } from './lib/queryClient';

const queryClient = createQueryClient();
const basename = import.meta.env.BASE_URL.replace(/\/$/, '') || '/';

export function App() {
  return (
    <ErrorBoundary>
      <QueryClientProvider client={queryClient}>
        <BrowserRouter
          basename={basename}
          future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
        >
          <AuthProvider>
            <Routes>
              <Route element={<Layout />}>
                <Route index element={<HomePage />} />
                <Route path="login" element={<LoginPage />} />
                <Route path="register" element={<RegisterPage />} />
                <Route path="forgot-password" element={<ForgotPasswordPage />} />
                <Route path="reset-password" element={<ResetPasswordPage />} />
                <Route path="verify-email" element={<VerifyEmailPage />} />
                <Route path="providers" element={<ProviderSearchPage />} />
                <Route path="providers/:id" element={<ProviderDetailPage />} />
                <Route path="booking/success" element={<BookingSuccessPage />} />
                <Route path="booking/cancelled" element={<BookingCancelledPage />} />
                <Route path="forbidden" element={<ForbiddenPage />} />
                <Route
                  path="appointments"
                  element={
                    <ProtectedRoute>
                      <AppointmentsPage />
                    </ProtectedRoute>
                  }
                />
                <Route
                  path="appointments/:id"
                  element={
                    <ProtectedRoute>
                      <AppointmentDetailPage />
                    </ProtectedRoute>
                  }
                />
                <Route
                  path="dashboard"
                  element={
                    <ProtectedRoute>
                      <PatientDashboardPage />
                    </ProtectedRoute>
                  }
                />
                <Route
                  path="booking/:providerId"
                  element={
                    <ProtectedRoute>
                      <BookingWizardPage />
                    </ProtectedRoute>
                  }
                />
                <Route
                  path="notifications"
                  element={
                    <ProtectedRoute>
                      <NotificationsPage />
                    </ProtectedRoute>
                  }
                />
                <Route
                  path="doctor"
                  element={
                    <ProtectedRoute roles={['Doctor', 'Admin', 'ClinicManager']}>
                      <DoctorDashboardPage />
                    </ProtectedRoute>
                  }
                />
                <Route
                  path="admin"
                  element={
                    <ProtectedRoute roles={['Admin']}>
                      <AdminPage />
                    </ProtectedRoute>
                  }
                />
                <Route path="home" element={<Navigate to="/" replace />} />
                <Route path="*" element={<NotFoundPage />} />
              </Route>
            </Routes>
          </AuthProvider>
        </BrowserRouter>
      </QueryClientProvider>
    </ErrorBoundary>
  );
}
