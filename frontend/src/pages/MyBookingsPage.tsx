import React, { useEffect, useState } from 'react';
import { apiClient, getErrorMessage } from '../api/client';
import { ApiResponse, BookingItem } from '../types';

export const MyBookingsPage: React.FC = () => {
  const [bookings, setBookings] = useState<BookingItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [cancellingId, setCancellingId] = useState<number | null>(null);
  const [error, setError] = useState('');
  const [feedback, setFeedback] = useState('');

  const loadBookings = async () => {
    setLoading(true);
    setError('');
    try {
      const res = await apiClient.get<ApiResponse<BookingItem[]>>('/bookings/my');
      setBookings(res.data.data);
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadBookings();
  }, []);

  const handleCancel = async (bookingId: number) => {
    setCancellingId(bookingId);
    setError('');
    setFeedback('');
    try {
      await apiClient.post(`/bookings/${bookingId}/cancel`);
      setFeedback('Booking cancelled successfully. Any waitlisted participant has been auto-promoted.');
      await loadBookings();
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setCancellingId(null);
    }
  };

  const badgeClass = (status: BookingItem['status']) => {
    if (status === 'Confirmed') return 'badge-green';
    if (status === 'Waitlisted') return 'badge-amber';
    return 'badge-gray';
  };

  return (
    <div>
      <div className="page-header">
        <div>
          <h1 className="page-title">My Bookings</h1>
          <p style={{ color: 'var(--text-secondary)', fontSize: '0.92rem' }}>
            Track your confirmed seats, waitlist positions, and booking history
          </p>
        </div>
      </div>

      {error && <div className="alert alert-error">{error}</div>}
      {feedback && <div className="alert alert-success">{feedback}</div>}

      {loading ? (
        <div className="spinner">Loading bookings...</div>
      ) : bookings.length === 0 ? (
        <div className="card" style={{ textAlign: 'center', color: 'var(--text-secondary)' }}>
          You haven&apos;t booked any events yet.
        </div>
      ) : (
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Event</th>
                <th>Location</th>
                <th>Start Date</th>
                <th>Status</th>
                <th>Booked At</th>
                <th>Action</th>
              </tr>
            </thead>
            <tbody>
              {bookings.map((b) => (
                <tr key={b.id}>
                  <td style={{ fontWeight: 600, color: 'var(--green-900)' }}>{b.eventTitle}</td>
                  <td>{b.eventLocation}</td>
                  <td>{new Date(b.eventStartDate).toLocaleString()}</td>
                  <td>
                    <span className={`badge ${badgeClass(b.status)}`}>
                      {b.status}
                      {b.status === 'Waitlisted' && b.waitlistPosition ? ` (#${b.waitlistPosition})` : ''}
                    </span>
                  </td>
                  <td>{new Date(b.bookedAt).toLocaleDateString()}</td>
                  <td>
                    {b.status !== 'Cancelled' ? (
                      <button
                        type="button"
                        className="btn btn-danger btn-sm"
                        disabled={cancellingId === b.id}
                        onClick={() => handleCancel(b.id)}
                      >
                        {cancellingId === b.id ? 'Cancelling...' : 'Cancel'}
                      </button>
                    ) : (
                      <span style={{ color: 'var(--text-muted)', fontSize: '0.82rem' }}>Cancelled</span>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
};
