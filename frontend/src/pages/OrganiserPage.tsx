import React, { useCallback, useEffect, useState } from 'react';
import { apiClient, getErrorMessage } from '../api/client';
import {
  ApiResponse,
  BookingItem,
  DashboardSummary,
  EventCategory,
  EventItem,
  PagedResult,
} from '../types';

interface EventFormState {
  title: string;
  description: string;
  location: string;
  startDate: string;
  endDate: string;
  capacity: number;
  categoryId: number;
}

const defaultForm = (categories: EventCategory[]): EventFormState => {
  const start = new Date(Date.now() + 7 * 86400000);
  const end = new Date(start.getTime() + 3 * 3600000);
  return {
    title: '',
    description: '',
    location: '',
    startDate: start.toISOString().slice(0, 16),
    endDate: end.toISOString().slice(0, 16),
    capacity: 30,
    categoryId: categories[0]?.id ?? 1,
  };
};

export const OrganiserPage: React.FC = () => {
  const [summary, setSummary] = useState<DashboardSummary | null>(null);
  const [events, setEvents] = useState<EventItem[]>([]);
  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [feedback, setFeedback] = useState('');

  const [showModal, setShowModal] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [form, setForm] = useState<EventFormState>(defaultForm([]));
  const [saving, setSaving] = useState(false);

  const [participantsModalEvent, setParticipantsModalEvent] = useState<EventItem | null>(null);
  const [eventBookings, setEventBookings] = useState<BookingItem[]>([]);
  const [loadingBookings, setLoadingBookings] = useState(false);

  const loadAll = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [catRes, evRes, dashRes] = await Promise.all([
        apiClient.get<ApiResponse<EventCategory[]>>('/events/categories'),
        apiClient.get<ApiResponse<PagedResult<EventItem>>>('/events', { params: { page: 1, pageSize: 50 } }),
        apiClient.get<ApiResponse<DashboardSummary>>('/reports/dashboard'),
      ]);
      setCategories(catRes.data.data);
      setEvents(evRes.data.data.items);
      setSummary(dashRes.data.data);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadAll();
  }, [loadAll]);

  const openCreate = () => {
    setEditingId(null);
    setForm(defaultForm(categories));
    setShowModal(true);
  };

  const openEdit = (ev: EventItem) => {
    setEditingId(ev.id);
    setForm({
      title: ev.title,
      description: ev.description,
      location: ev.location,
      startDate: new Date(ev.startDate).toISOString().slice(0, 16),
      endDate: new Date(ev.endDate).toISOString().slice(0, 16),
      capacity: ev.capacity,
      categoryId: ev.categoryId,
    });
    setShowModal(true);
  };

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError('');
    setFeedback('');
    try {
      const payload = {
        ...form,
        startDate: new Date(form.startDate).toISOString(),
        endDate: new Date(form.endDate).toISOString(),
      };
      if (editingId) {
        await apiClient.put(`/events/${editingId}`, payload);
        setFeedback('Event updated successfully.');
      } else {
        await apiClient.post('/events', payload);
        setFeedback('Event created as Draft.');
      }
      setShowModal(false);
      await loadAll();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setSaving(false);
    }
  };

  const runAction = async (method: 'post' | 'delete', url: string, successMsg: string) => {
    setError('');
    setFeedback('');
    try {
      if (method === 'delete') await apiClient.delete(url);
      else await apiClient.post(url);
      setFeedback(successMsg);
      await loadAll();
    } catch (err) {
      setError(getErrorMessage(err));
    }
  };

  const viewParticipants = async (ev: EventItem) => {
    setParticipantsModalEvent(ev);
    setLoadingBookings(true);
    try {
      const res = await apiClient.get<ApiResponse<BookingItem[]>>(`/events/${ev.id}/bookings`);
      setEventBookings(res.data.data);
    } catch (err) {
      setError(getErrorMessage(err));
      setParticipantsModalEvent(null);
    } finally {
      setLoadingBookings(false);
    }
  };

  const statusBadge = (status: EventItem['status']) => {
    if (status === 'Published') return 'badge-green';
    if (status === 'Draft') return 'badge-amber';
    if (status === 'Cancelled') return 'badge-red';
    return 'badge-gray';
  };

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Organiser Hub</h1>
          <p style={{ color: 'var(--text-secondary)', fontSize: '0.92rem' }}>
            Create, publish, manage capacity, and track event participants
          </p>
        </div>
        <button type="button" className="btn btn-primary" onClick={openCreate}>
          + Create Event
        </button>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {feedback && <div className="alert alert-success">{feedback}</div>}

      {summary && (
        <div className="grid-kpis">
          <div className="kpi-card">
            <div className="kpi-label">Total Events</div>
            <div className="kpi-value">{summary.totalEvents}</div>
          </div>
          <div className="kpi-card">
            <div className="kpi-label">Published</div>
            <div className="kpi-value">{summary.publishedEvents}</div>
          </div>
          <div className="kpi-card">
            <div className="kpi-label">Confirmed Seats</div>
            <div className="kpi-value">{summary.totalConfirmedBookings}</div>
          </div>
          <div className="kpi-card">
            <div className="kpi-label">Waitlisted</div>
            <div className="kpi-value">{summary.totalWaitlistedBookings}</div>
          </div>
        </div>
      )}

      {loading ? (
        <div className="spinner">Loading organiser events...</div>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Title</th>
                <th>Category</th>
                <th>Start</th>
                <th>Capacity</th>
                <th>Status</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {events.map((ev) => (
                <tr key={ev.id}>
                  <td style={{ fontWeight: 600, color: 'var(--green-900)' }}>{ev.title}</td>
                  <td>{ev.categoryName}</td>
                  <td>{new Date(ev.startDate).toLocaleDateString()}</td>
                  <td>
                    {ev.confirmedCount}/{ev.capacity}
                    {ev.waitlistCount > 0 && (
                      <span style={{ color: 'var(--amber-700)', fontSize: '0.8rem' }}>
                        {' '}
                        (+{ev.waitlistCount} WL)
                      </span>
                    )}
                  </td>
                  <td>
                    <span className={`badge ${statusBadge(ev.status)}`}>{ev.status}</span>
                  </td>
                  <td>
                    <div style={{ display: 'flex', gap: '0.35rem', flexWrap: 'wrap' }}>
                      <button type="button" className="btn btn-outline btn-sm" onClick={() => viewParticipants(ev)}>
                        Participants
                      </button>
                      {ev.status === 'Draft' && (
                        <>
                          <button type="button" className="btn btn-outline btn-sm" onClick={() => openEdit(ev)}>
                            Edit
                          </button>
                          <button
                            type="button"
                            className="btn btn-primary btn-sm"
                            onClick={() => runAction('post', `/events/${ev.id}/publish`, 'Event published.')}
                          >
                            Publish
                          </button>
                          <button
                            type="button"
                            className="btn btn-danger btn-sm"
                            onClick={() => runAction('delete', `/events/${ev.id}`, 'Draft deleted.')}
                          >
                            Delete
                          </button>
                        </>
                      )}
                      {ev.status === 'Published' && (
                        <>
                          <button type="button" className="btn btn-outline btn-sm" onClick={() => openEdit(ev)}>
                            Edit
                          </button>
                          <button
                            type="button"
                            className="btn btn-outline btn-sm"
                            onClick={() => runAction('post', `/events/${ev.id}/remind`, 'Reminders dispatched.')}
                          >
                            Remind
                          </button>
                          <button
                            type="button"
                            className="btn btn-outline btn-sm"
                            onClick={() => runAction('post', `/events/${ev.id}/complete`, 'Marked completed.')}
                          >
                            Complete
                          </button>
                          <button
                            type="button"
                            className="btn btn-danger btn-sm"
                            onClick={() => runAction('post', `/events/${ev.id}/cancel`, 'Event cancelled.')}
                          >
                            Cancel
                          </button>
                        </>
                      )}
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      {showModal && (
        <div className="modal-backdrop">
          <div className="modal">
            <h2 style={{ color: 'var(--green-900)', marginBottom: '1rem' }}>
              {editingId ? 'Edit Event' : 'Create New Event'}
            </h2>
            <form onSubmit={handleSave}>
              <div className="form-group">
                <label className="form-label">Title</label>
                <input
                  className="form-control"
                  value={form.title}
                  onChange={(e) => setForm({ ...form, title: e.target.value })}
                  required
                />
              </div>
              <div className="form-group">
                <label className="form-label">Category</label>
                <select
                  className="form-control"
                  value={form.categoryId}
                  onChange={(e) => setForm({ ...form, categoryId: Number(e.target.value) })}
                >
                  {categories.map((c) => (
                    <option key={c.id} value={c.id}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </div>
              <div className="form-group">
                <label className="form-label">Description</label>
                <textarea
                  className="form-control"
                  rows={3}
                  value={form.description}
                  onChange={(e) => setForm({ ...form, description: e.target.value })}
                  required
                />
              </div>
              <div className="form-group">
                <label className="form-label">Location</label>
                <input
                  className="form-control"
                  value={form.location}
                  onChange={(e) => setForm({ ...form, location: e.target.value })}
                  required
                />
              </div>
              <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.75rem' }}>
                <div className="form-group">
                  <label className="form-label">Start Date</label>
                  <input
                    type="datetime-local"
                    className="form-control"
                    value={form.startDate}
                    onChange={(e) => setForm({ ...form, startDate: e.target.value })}
                    required
                  />
                </div>
                <div className="form-group">
                  <label className="form-label">End Date</label>
                  <input
                    type="datetime-local"
                    className="form-control"
                    value={form.endDate}
                    onChange={(e) => setForm({ ...form, endDate: e.target.value })}
                    required
                  />
                </div>
              </div>
              <div className="form-group">
                <label className="form-label">Capacity</label>
                <input
                  type="number"
                  min={1}
                  max={10000}
                  className="form-control"
                  value={form.capacity}
                  onChange={(e) => setForm({ ...form, capacity: Number(e.target.value) })}
                  required
                />
              </div>
              <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.6rem' }}>
                <button type="button" className="btn btn-outline" onClick={() => setShowModal(false)}>
                  Close
                </button>
                <button type="submit" className="btn btn-primary" disabled={saving}>
                  {saving ? 'Saving...' : 'Save Event'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {participantsModalEvent && (
        <div className="modal-backdrop">
          <div className="modal" style={{ maxWidth: 680 }}>
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: '1rem' }}>
              <h2 style={{ color: 'var(--green-900)', fontSize: '1.15rem' }}>
                Participants — {participantsModalEvent.title}
              </h2>
              <button type="button" className="btn btn-outline btn-sm" onClick={() => setParticipantsModalEvent(null)}>
                Close
              </button>
            </div>
            {loadingBookings ? (
              <div className="spinner">Loading participants...</div>
            ) : eventBookings.length === 0 ? (
              <p style={{ color: 'var(--text-secondary)' }}>No bookings for this event yet.</p>
            ) : (
              <div className="table-wrap">
                <table>
                  <thead>
                    <tr>
                      <th>Participant</th>
                      <th>Email</th>
                      <th>Status</th>
                      <th>Booked At</th>
                    </tr>
                  </thead>
                  <tbody>
                    {eventBookings.map((b) => (
                      <tr key={b.id}>
                        <td>{b.userName}</td>
                        <td>{b.userEmail}</td>
                        <td>
                          <span
                            className={`badge ${
                              b.status === 'Confirmed'
                                ? 'badge-green'
                                : b.status === 'Waitlisted'
                                ? 'badge-amber'
                                : 'badge-gray'
                            }`}
                          >
                            {b.status}
                            {b.status === 'Waitlisted' && b.waitlistPosition ? ` #${b.waitlistPosition}` : ''}
                          </span>
                        </td>
                        <td>{new Date(b.bookedAt).toLocaleString()}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
};
