import React, { useEffect, useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router-dom';
import { apiClient } from '../api/client';
import { useAuth } from '../context/AuthContext';
import { ApiResponse, NotificationItem } from '../types';

export const Layout: React.FC = () => {
  const { user, hasRole, logout } = useAuth();
  const navigate = useNavigate();
  const [unreadCount, setUnreadCount] = useState(0);

  useEffect(() => {
    apiClient
      .get<ApiResponse<NotificationItem[]>>('/notifications/my')
      .then((res) => setUnreadCount(res.data.data.filter((n) => !n.isRead).length))
      .catch(() => setUnreadCount(0));
  }, []);

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  return (
    <div>
      <header className="navbar">
        <div className="navbar-inner">
          <NavLink to="/events" className="brand">
            <span className="brand-badge">S</span>
            <span>Samaroh</span>
          </NavLink>

          <nav className="nav-links">
            <NavLink to="/events" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
              Events
            </NavLink>
            <NavLink to="/my-bookings" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
              My Bookings
            </NavLink>
            {hasRole(['Admin', 'Organiser']) && (
              <NavLink to="/organiser" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                Organiser Hub
              </NavLink>
            )}
            {hasRole(['Admin']) && (
              <NavLink to="/admin" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
                Admin Console
              </NavLink>
            )}
            <NavLink to="/notifications" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
              Alerts {unreadCount > 0 && <span className="badge badge-green">{unreadCount}</span>}
            </NavLink>
            <NavLink to="/profile" className={({ isActive }) => `nav-link ${isActive ? 'active' : ''}`}>
              Profile
            </NavLink>
          </nav>

          <div className="nav-user">
            <span className="badge badge-green">{user?.roles[0] ?? 'User'}</span>
            <span style={{ fontSize: '0.88rem', color: 'var(--text-secondary)', fontWeight: 500 }}>
              {user?.fullName}
            </span>
            <button type="button" className="btn btn-outline btn-sm" onClick={handleLogout}>
              Logout
            </button>
          </div>
        </div>
      </header>

      <main className="container">
        <Outlet />
      </main>
    </div>
  );
};
