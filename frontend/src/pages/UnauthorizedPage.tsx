import React from 'react';
import { Link } from 'react-router-dom';

export const UnauthorizedPage: React.FC = () => (
  <div className="card" style={{ maxWidth: 480, margin: '3rem auto', textAlign: 'center' }}>
    <h1 style={{ color: 'var(--green-900)', marginBottom: '0.5rem' }}>Access Denied</h1>
    <p style={{ color: 'var(--text-secondary)', marginBottom: '1rem' }}>
      You do not have permission to view this page.
    </p>
    <Link to="/events" className="btn btn-primary">
      Back to Events
    </Link>
  </div>
);
