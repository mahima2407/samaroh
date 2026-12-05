import React, { useCallback, useEffect, useState } from 'react';
import { apiClient, getErrorMessage } from '../api/client';
import { ApiResponse, BookingItem, EventCategory, EventItem, PagedResult } from '../types';

export const EventsPage: React.FC = () => {
  const [events, setEvents] = useState<EventItem[]>([]);
  const [categories, setCategories] = useState<EventCategory[]>([]);
  const [search, setSearch] = useState('');
  const [categoryId, setCategoryId] = useState<string>('');
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const [loading, setLoading] = useState(true);
  const [bookingId, setBookingId] = useState<number | null>(null);
  const [error, setError] = useState('');
  const [feedback, setFeedback] = useState('');

  useEffect(() => {
    apiClient
      .get<ApiResponse<EventCategory[]>>('/events/categories')
      .then((res) => setCategories(res.data.data))
      .catch(() => {});
  }, []);

  const loadEvents = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const params: Record<string, string | number> = { page, pageSize: 6 };
      if (search.trim()) params.search = search.trim();
      if (categoryId) params.categoryId = Number(categoryId);

      const res = await apiClient.get<ApiResponse<PagedResult<EventItem>>>('/events', { params });
      setEvents(res.data.data.items);
      setTotalPages(Math.max(1, res.data.data.totalPages));
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  }, [page, search, categoryId]);

  useEffect(() => {
    loadEvents();
  }, [loadEvents]);

  const handleBook = async (eventId: number) => {
    setBookingId(eventId);
    setError('');
    setFeedback('');
    try {
      const res = await apiClient.post<ApiResponse<BookingItem>>('/bookings', { eventId });
      setFeedback(res.data.message);
      await loadEvents();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setBookingId(null);
    }
  };

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">Upcoming Events</h1>
          <p style={{ color: 'var(--text-secondary)', fontSize: '0.92rem' }}>
            Browse conferences, trainings, workshops, webinars, hackathons, and cultural events
          </p>
        </div>
      </div>

      <div className="filter-bar">
        <input
          type="text"
          className="form-control"
          style={{ flex: '1 1 240px' }}
          placeholder="Search by title, description, or location..."
          value={search}
          onChange={(e) => {
            setPage(1);
            setSearch(e.target.value);
          }}
        />
        <select
          className="form-control"
          style={{ flex: '0 1 200px' }}
          value={categoryId}
          onChange={(e) => {
            setPage(1);
            setCategoryId(e.target.value);
          }}
        >
          <option value="">All Categories</option>
          {categories.map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {feedback && <div className="alert alert-success">{feedback}</div>}

      {loading ? (
        <div className="spinner">Loading events...</div>
      ) : events.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--text-secondary)' }}>
          No matching events found.
        </div>
      ) : (
        <div className="grid-cards">
          {events.map((ev) => {
            const pct = ev.capacity > 0 ? Math.min(100, Math.round((ev.confirmedCount / ev.capacity) * 100)) : 0;
            const isFull = ev.availableSeats === 0;
            return (
              <div key={ev.id} className="card" style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
                <div className="card-header" style={{ marginBottom: 0 }}>
                  <span className="badge badge-green">{ev.categoryName}</span>
                  <span className={`badge ${ev.status === 'Published' ? 'badge-green' : 'badge-gray'}`}>
                    {ev.status}
                  </span>
                </div>

                <div>
                  <h2 style={{ fontSize: '1.12rem', color: 'var(--green-900)', marginBottom: '0.3rem' }}>
                    {ev.title}
                  </h2>
                  <p style={{ fontSize: '0.88rem', color: 'var(--text-secondary)' }}>{ev.description}</p>
                </div>

                <div style={{ fontSize: '0.84rem', color: 'var(--text-secondary)', display: 'grid', gap: '0.2rem' }}>
                  <div>📍 {ev.location}</div>
                  <div>🗓 {new Date(ev.startDate).toLocaleString()}</div>
                  <div>👤 Organised by {ev.organiserName}</div>
                </div>

                <div>
                  <div style={{ display: 'flex', justifyContent: 'space-between', fontSize: '0.82rem', fontWeight: 600 }}>
                    <span>
                      {ev.confirmedCount} / {ev.capacity} seats filled
                    </span>
                    <span style={{ color: isFull ? 'var(--amber-700)' : 'var(--green-700)' }}>
                      {isFull ? `Waitlist (${ev.waitlistCount})` : `${ev.availableSeats} left`}
                    </span>
                  </div>
                  <div className="progress-track">
                    <div className="progress-fill" style={{ width: `${pct}%` }} />
                  </div>
                </div>

                <button
                  type="button"
                  className="btn btn-primary"
                  style={{ marginTop: 'auto' }}
                  disabled={bookingId === ev.id || ev.status !== 'Published'}
                  onClick={() => handleBook(ev.id)}
                >
                  {bookingId === ev.id
                    ? 'Processing...'
                    : isFull
                    ? 'Join Waitlist'
                    : 'Book Seat'}
                </button>
              </div>
            );
          })}
        </div>
      )}

      {totalPages > 1 && (
        <div style={{ display: 'flex', justifyContent: 'center', gap: '0.75rem', marginTop: '1.5rem' }}>
          <button
            type="button"
            className="btn btn-outline btn-sm"
            disabled={page <= 1}
            onClick={() => setPage((p) => p - 1)}
          >
            Previous
          </button>
          <span style={{ alignSelf: 'center', fontSize: '0.9rem', color: 'var(--text-secondary)' }}>
            Page {page} of {totalPages}
          </span>
          <button
            type="button"
            className="btn btn-outline btn-sm"
            disabled={page >= totalPages}
            onClick={() => setPage((p) => p + 1)}
          >
            Next
          </button>
        </div>
      )}
    </div>
  );
};
