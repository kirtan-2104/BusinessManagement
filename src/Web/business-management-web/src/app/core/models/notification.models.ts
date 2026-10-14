export enum NotificationSeverity {
  Info = 0,
  Success = 1,
  Warning = 2,
  Error = 3
}

export interface InAppNotification {
  id: string;
  userId?: string;
  title: string;
  message: string;
  severity: NotificationSeverity;
  linkUrl?: string;
  isRead: boolean;
  readAtUtc?: string;
  createdAtUtc: string;
}

export interface CreateNotificationRequest {
  userId?: string;
  title: string;
  message: string;
  severity: NotificationSeverity;
  linkUrl?: string;
}
