import { Component, type ReactNode } from 'react';
import { RouterProvider } from 'react-router-dom';
import { ErrorPage, OfflinePage, useOnlineStatus } from '@/components/blocks/system';
import { Toaster } from '@/components/Toaster';
import { StoreProvider } from '@/data/store';
import { useTheme } from '@/lib/theme';
import { router } from './router';

class AppErrorBoundary extends Component<
  { children: ReactNode },
  { hasError: boolean; errorId: string }
> {
  state = { hasError: false, errorId: '' };

  static getDerivedStateFromError() {
    return {
      hasError: true,
      errorId: `TT-${Date.now().toString(36).toUpperCase()}`,
    };
  }

  render() {
    if (this.state.hasError) {
      return (
        <div className="grid min-h-full place-items-center bg-background p-4">
          <ErrorPage
            status="500"
            errorId={this.state.errorId}
            onHome={() => window.location.assign('/')}
            onRetry={() => window.location.reload()}
          />
        </div>
      );
    }
    return this.props.children;
  }
}

export function App() {
  useTheme();
  const online = useOnlineStatus();

  return (
    <AppErrorBoundary>
      <StoreProvider>
        {!online ? (
          <OfflinePage onRetry={() => window.location.reload()} />
        ) : (
          <RouterProvider router={router} />
        )}
        <Toaster />
      </StoreProvider>
    </AppErrorBoundary>
  );
}

