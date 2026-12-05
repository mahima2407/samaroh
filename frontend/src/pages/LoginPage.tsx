import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { getErrorMessage } from '../api/client';
import { useAuth } from '../context/AuthContext';

export const LoginPage: React.FC = () => {
  const { login } = useAuth();
  const navigate = useNavigate();

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const performLogin = async (targetEmail: string, targetPassword: string) => {
    setError('');
    setLoading(true);
    try {
      const user = await login(targetEmail, targetPassword);
      if (user.roles.includes('Admin')) navigate('/admin');
      else if (user.roles.includes('Organiser')) navigate('/organiser');
      else navigate('/events');
    } catch (err) {
      setError(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    await performLogin(email, password);
  };

  const handleDemoLogin = async (demoEmail: string, demoPassword: string) => {
    setEmail(demoEmail);
    setPassword(demoPassword);
    await performLogin(demoEmail, demoPassword);
  };

  return (
    <div className="auth-wrapper">
      <div className="auth-card">
        <div style={{ display: 'flex', alignItems: 'center', gap: '0.6rem', marginBottom: '0.75rem' }}>
          <span className="brand-badge">S</span>
          <h1 style={{ fontSize: '1.45rem', color: 'var(--green-900)' }}>Samaroh</h1>
        </div>
        <p style={{ color: 'var(--text-secondary)', fontSize: '0.92rem', marginBottom: '1.25rem' }}>
          Sign in to Events Management Pvt Ltd
        </p>

        {error && <div className="alert alert-error">{error}</div>}

        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label className="form-label">Email</label>
            <input
              type="email"
              className="form-control"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="name@samaroh.com"
              required
            />
          </div>

          <div className="form-group">
            <label className="form-label">Password</label>
            <input
              type="password"
              className="form-control"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Enter password"
              required
            />
          </div>

          <button type="submit" className="btn btn-primary" style={{ width: '100%' }} disabled={loading}>
            {loading ? 'Signing in...' : 'Sign In'}
          </button>
        </form>

        <div style={{ marginTop: '1.25rem', paddingTop: '1rem', borderTop: '1px solid var(--border-light)' }}>
          <p style={{ fontSize: '0.8rem', color: 'var(--text-muted)', marginBottom: '0.5rem' }}>
            One-click demo sign-in:
          </p>
          <div style={{ display: 'flex', gap: '0.4rem', flexWrap: 'wrap' }}>
            <button
              type="button"
              className="btn btn-outline btn-sm"
              disabled={loading}
              onClick={() => handleDemoLogin('admin@samaroh.com', 'Admin@123!')}
            >
              Super Admin
            </button>
            <button
              type="button"
              className="btn btn-outline btn-sm"
              disabled={loading}
              onClick={() => handleDemoLogin('organiser@samaroh.com', 'Organiser@123!')}
            >
              Organiser
            </button>
            <button
              type="button"
              className="btn btn-outline btn-sm"
              disabled={loading}
              onClick={() => handleDemoLogin('participant@samaroh.com', 'Participant@123!')}
            >
              Participant
            </button>
          </div>
        </div>

        <p style={{ marginTop: '1.25rem', fontSize: '0.9rem', textAlign: 'center', color: 'var(--text-secondary)' }}>
          New participant? <Link to="/register">Create an account</Link>
        </p>
      </div>
    </div>
  );
};
