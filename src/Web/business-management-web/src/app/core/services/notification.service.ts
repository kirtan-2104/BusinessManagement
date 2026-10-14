import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { ApiResponse } from '../models/auth.models';
import { InAppNotification } from '../models/notification.models';

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private readonly http = inject(HttpClient);

  readonly notifications = signal<InAppNotification[]>([]);
  readonly unreadCount = signal<number>(0);

  loadNotifications(unreadOnly = false): Observable<ApiResponse<InAppNotification[]>> {
    const params = new HttpParams().set('unreadOnly', unreadOnly.toString());
    return this.http.get<ApiResponse<InAppNotification[]>>('/api/v1/notifications', { params }).pipe(
      tap(res => {
        if (res.success && res.data) {
          this.notifications.set(res.data);
        }
      })
    );
  }

  refreshUnreadCount(): Observable<ApiResponse<number>> {
    return this.http.get<ApiResponse<number>>('/api/v1/notifications/unread-count').pipe(
      tap(res => {
        if (res.success && typeof res.data === 'number') {
          this.unreadCount.set(res.data);
        }
      })
    );
  }

  markAsRead(id: string): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>(`/api/v1/notifications/${id}/read`, {}).pipe(
      tap(res => {
        if (res.success) {
          this.notifications.update(items =>
            items.map(n => n.id === id ? { ...n, isRead: true } : n)
          );
          this.unreadCount.update(c => Math.max(0, c - 1));
        }
      })
    );
  }

  markAllAsRead(): Observable<ApiResponse<boolean>> {
    return this.http.post<ApiResponse<boolean>>('/api/v1/notifications/read-all', {}).pipe(
      tap(res => {
        if (res.success) {
          this.notifications.update(items =>
            items.map(n => ({ ...n, isRead: true }))
          );
          this.unreadCount.set(0);
        }
      })
    );
  }
}
