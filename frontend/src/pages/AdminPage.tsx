import React, { useEffect, useState } from 'react';
import { apiClient, getErrorMessage } from '../api/client';
import { AdminUser, ApiResponse, AttendanceReportItem, DashboardSummary, Role } from '../types';

export const AdminPage: React.FC = () => {
  const [summary, setSummary] = useState<DashboardSummary | null>(null);
  const [attendance, setAttendance] = useState<AttendanceReportItem[]>([]);
  const [users, setUsers] = useState<AdminUser[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [feedback, setFeedback] = useState('');

  const loadAdminData = async () => {
    setLoading(true);
    setError('');
    try {
      const [dashRes, attRes, userRes] = await Promise.all([
        apiClient.get<ApiResponse<DashboardSummary>>('/reports/dashboard'),
        apiClient.get<ApiResponse<AttendanceReportItem[]>>('/reports/attendance'),
        apiClient.get<ApiResponse<AdminUser[]>>('/admin/users'),
      ]);
      setSummary(dashRes.data.data);
      setAttendance(attRes.data.data);
      setUsers(userRes.data.data);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadAdminData();
  }, []);

  const handleRoleChange = async (userId: string, role: Role) => {
    setError('');
    setFeedback('');
    try {
      await apiClient.put(`/admin/users/${userId}/role`, { role });
      setFeedback(`Updated user role to ${role}.`);
      await loadAdminData();
    } catch (err) {
      setError(getErrorMessage(err));
    }
  };

  if (loading) return <div className="spinner">Loading Super Admin console...</div>;

  return (
    <div style={{ display: 'grid', gap: '1.75rem' }}>
      <div className="page-header" style={{ marginBottom: 0 }}>
        <div>
          <h1 className="page-title">Super Admin Console</h1>
          <p style={{ color: 'var(--text-secondary)', fontSize: '0.92rem' }}>
            Platform-wide analytics, attendance reports, and user role governance
          </p>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {feedback && <div className="alert alert-success">{feedback}</div>}

      {summary && (
        <div className="grid-kpis" style={{ marginBottom: 0 }}>
          <div className="kpi-card">
            <div className="kpi-label">Total Events</div>
            <div className="kpi-value">{summary.totalEvents}</div>
          </div>
          <div className="kpi-card">
            <div className="kpi-label">Upcoming Published</div>
            <div className="kpi-value">{summary.upcomingEventsCount}</div>
          </div>
          <div className="kpi-card">
            <div className="kpi-label">Confirmed Bookings</div>
            <div className="kpi-value">{summary.totalConfirmedBookings}</div>
          </div>
          <div className="kpi-card">
            <div className="kpi-label">Waitlisted</div>
            <div className="kpi-value">{summary.totalWaitlistedBookings}</div>
          </div>
        </div>
      )}

      <section>
        <h2 style={{ fontSize: '1.15rem', color: 'var(--green-900)', marginBottom: '0.75rem' }}>
          Attendance & Occupancy Report
        </h2>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Event</th>
                <th>Category</th>
                <th>Status</th>
                <th>Confirmed / Capacity</th>
                <th>Waitlist</th>
                <th>Cancelled</th>
                <th>Occupancy</th>
              </tr>
            </thead>
            <tbody>
              {attendance.map((item) => (
                <tr key={item.eventId}>
                  <td style={{ fontWeight: 600 }}>{item.title}</td>
                  <td>{item.categoryName}</td>
                  <td>
                    <span className="badge badge-green">{item.status}</span>
                  </td>
                  <td>
                    {item.confirmedCount} / {item.capacity}
                  </td>
                  <td>{item.waitlistCount}</td>
                  <td>{item.cancelledCount}</td>
                  <td style={{ minWidth: 130 }}>
                    <div style={{ fontSize: '0.82rem', fontWeight: 600 }}>{item.occupancyPercentage}%</div>
                    <div className="progress-track">
                      <div className="progress-fill" style={{ width: `${Math.min(100, item.occupancyPercentage)}%` }} />
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>

      <section>
        <h2 style={{ fontSize: '1.15rem', color: 'var(--green-900)', marginBottom: '0.75rem' }}>
          User & Role Management
        </h2>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Name</th>
                <th>Email</th>
                <th>Department</th>
                <th>Current Role</th>
                <th>Change Role</th>
              </tr>
            </thead>
            <tbody>
              {users.map((u) => (
                <tr key={u.id}>
                  <td style={{ fontWeight: 600 }}>{u.fullName}</td>
                  <td>{u.email}</td>
                  <td>{u.department || '—'}</td>
                  <td>
                    <span className="badge badge-green">{u.roles[0] ?? 'Participant'}</span>
                  </td>
                  <td>
                    <select
                      className="form-control"
                      style={{ maxWidth: 170, padding: '0.35rem 0.6rem' }}
                      value={u.roles[0] ?? 'Participant'}
                      onChange={(e) => handleRoleChange(u.id, e.target.value as Role)}
                    >
                      <option value="Participant">Participant</option>
                      <option value="Organiser">Organiser</option>
                      <option value="Admin">Admin (Super Admin)</option>
                    </select>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  );
};
