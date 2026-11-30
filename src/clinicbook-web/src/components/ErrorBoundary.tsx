import { Component, type ErrorInfo, type ReactNode } from 'react';

import { Alert } from './ui';

interface ErrorBoundaryProps {
  children: ReactNode;
}

interface ErrorBoundaryState {
  hasError: boolean;
}

export class ErrorBoundary extends Component<ErrorBoundaryProps, ErrorBoundaryState> {
  state: ErrorBoundaryState = { hasError: false };

  static getDerivedStateFromError(): ErrorBoundaryState {
    return { hasError: true };
  }

  componentDidCatch(error: Error, info: ErrorInfo): void {
    console.error('Unhandled UI error', error, info.componentStack);
  }

  render(): ReactNode {
    if (this.state.hasError) {
      return (
        <main className="container">
          <Alert tone="error" title="Something went wrong">
            <p>Reload the page to try again. If the problem continues, contact clinic support.</p>
          </Alert>
        </main>
      );
    }

    return this.props.children;
  }
}
