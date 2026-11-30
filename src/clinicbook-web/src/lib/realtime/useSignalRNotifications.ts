import { HubConnectionBuilder, type HubConnection } from '@microsoft/signalr';
import { useEffect } from 'react';

import { API_BASE_URL } from '../api/apiClient';
import type { RealtimeNotification } from '../api/types';

const HUB_URL = import.meta.env.VITE_SIGNALR_HUB_URL ?? `${API_BASE_URL}/hubs/notifications`;

export function useSignalRNotifications(
  enabled: boolean,
  onNotification: (notification: RealtimeNotification) => void
): void {
  useEffect(() => {
    if (!enabled) {
      return;
    }

    let connection: HubConnection | null = null;
    let disposed = false;

    const handler = (notification: RealtimeNotification) => {
      if (!disposed) {
        onNotification(notification);
      }
    };

    connection = new HubConnectionBuilder()
      .withUrl(HUB_URL, { withCredentials: true })
      .withAutomaticReconnect()
      .build();
    connection.on('notificationReceived', handler);
    void connection.start().catch(() => undefined);

    return () => {
      disposed = true;
      if (connection) {
        connection.off('notificationReceived', handler);
        void connection.stop();
      }
    };
  }, [enabled, onNotification]);
}
