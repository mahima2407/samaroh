export type Role = 'Admin' | 'Organiser' | 'Participant';
export type EventStatus = 'Draft' | 'Published' | 'Cancelled' | 'Completed';
export type BookingStatus = 'Confirmed' | 'Waitlisted' | 'Cancelled';

export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
  errors?: string[];
}

export interface UserProfile {
  id: string;
  fullName: string;
  email: string;
  department?: string;
  bio?: string;
  phoneNumber?: string;
  roles: Role[];
  createdAt: string;
}

export interface AuthResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserProfile;
}

export interface EventCategory {
  id: number;
  name: string;
  description?: string;
}

export interface EventItem {
  id: number;
  title: string;
  description: string;
  location: string;
  startDate: string;
  endDate: string;
  capacity: number;
  confirmedCount: number;
  waitlistCount: number;
  availableSeats: number;
  status: EventStatus;
  categoryId: number;
  categoryName: string;
  organiserId: string;
  organiserName: string;
  createdAt: string;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface BookingItem {
  id: number;
  eventId: number;
  eventTitle: string;
  eventLocation: string;
  eventStartDate: string;
  eventEndDate: string;
  userId: string;
  userName: string;
  userEmail: string;
  status: BookingStatus;
  waitlistPosition?: number;
  bookedAt: string;
  cancelledAt?: string;
  notes?: string;
}

export interface NotificationItem {
  id: number;
  eventId?: number;
  type: string;
  subject: string;
  message: string;
  isRead: boolean;
  createdAt: string;
}

export interface DashboardSummary {
  totalEvents: number;
  publishedEvents: number;
  draftEvents: number;
  cancelledEvents: number;
  completedEvents: number;
  totalConfirmedBookings: number;
  totalWaitlistedBookings: number;
  upcomingEventsCount: number;
}

export interface AttendanceReportItem {
  eventId: number;
  title: string;
  categoryName: string;
  status: EventStatus;
  startDate: string;
  capacity: number;
  confirmedCount: number;
  waitlistCount: number;
  cancelledCount: number;
  occupancyPercentage: number;
}

export interface AdminUser {
  id: string;
  fullName: string;
  email: string;
  department?: string;
  roles: Role[];
  createdAt: string;
}
