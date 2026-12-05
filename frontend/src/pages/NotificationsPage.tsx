import React, { useEffect, useState } from 'react';
import { apiClient, getErrorMessage } from '../api/client';
import { ApiResponse, NotificationItem } from '../types';

export const NotificationsPage: React.FC = () => {
  const [items, setItems] = useState<NotificationItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const load = async () => {
    setLoading(true);
    try {
      const res = await apiClient.get<ApiResponse<NotificationItem[]>>('/notifications/my');
      setItems(res.data.data);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
  }, []);

  const markRead = async (id: number) => {
    await apiClient.patch(`/notifications/${id}/read`);
    setItems((prev) => prev.map((n) => (n.id === id ? { ...n, isRead: true } : n)));
  };

  return (
    <div>
      <div className="page-header">
        <h1 className="page-title">Notifications & Alerts</h1>
      </div>
      {error && <div className="alert alert-error">{error}</div>}
      {loading ? (
        <div className="spinner">Loading alerts...</div>
      ) : items.length === 0 ? (
        <div className="card" style={{ color: 'var(--text-secondary)' }}>No notifications yet.</div>
      ) : (
        <div style={{ display: 'grid', gap: '0.75rem' }}>
          {items.map((n) => (
            <div
              key={n.id}
              className="card"
              style={{
                borderLeft: `4px solid ${n.isRead ? '#cbd5e1' : 'var(--green-600)'}`,
                display: 'flex',
                justifyContent: 'space-between',
                alignItems: 'center',
                gap: '1rem',
              }}
            >
              <div>
                <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBottom: '0.25rem' }}>
                  <span className="badge badge-green">{n.type}</span>
                  <strong style={{ color: 'var(--green-900)' }}>{n.subject}</strong>
                </div>
                <p style={{ fontSize: '0.9rem', color: 'var(--text-secondary)' }}>{n.message}</p>
                <span style={{ fontSize: '0.78rem', color: 'var(--text-muted)' }}>
                  {new Date(n.createdAt).toLocaleString()}
                </span>
              </div>
              {!n.isRead && (
                <button type="button" className="btn btn-outline btn-sm" onClick={() => markRead(n.id)}>
                  Mark Read
                </button>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
};
