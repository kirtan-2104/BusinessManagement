import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ToastService } from '../services/toast.service';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const toastService = inject(ToastService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Don't toast for login endpoint 401/400 (login form handles its own errors)
      if (req.url.includes('/api/v1/auth/login')) {
        return throwError(() => error);
      }

      let errorMessage = 'An unexpected error occurred.';
      let errorTitle = 'Request Failed';

      if (error.status === 0) {
        errorTitle = 'Network Connection Error';
        errorMessage = 'Unable to connect to the server. Please check your internet connection or server availability.';
      } else if (error.status === 400) {
        errorTitle = 'Validation Error (400)';
        if (error.error) {
          if (Array.isArray(error.error.errors) && error.error.errors.length > 0) {
            errorMessage = error.error.errors.map((e: any) => e.message || e).join('; ');
          } else if (typeof error.error.errors === 'object' && error.error.errors !== null) {
            const fieldErrors = Object.values(error.error.errors).flat();
            errorMessage = fieldErrors.length > 0 ? fieldErrors.join('; ') : (error.error.title || 'Invalid data provided.');
          } else if (error.error.message) {
            errorMessage = error.error.message;
          } else if (error.error.detail) {
            errorMessage = error.error.detail;
          } else if (typeof error.error === 'string') {
            errorMessage = error.error;
          } else {
            errorMessage = 'The server rejected the request due to invalid input data.';
          }
        }
      } else if (error.status === 401) {
        errorTitle = 'Session Expired (401)';
        errorMessage = 'Your security session has expired. Please sign in again to continue.';
      } else if (error.status === 403) {
        errorTitle = 'Access Denied (403)';
        errorMessage = 'You do not have the required permissions to perform this action.';
      } else if (error.status === 404) {
        errorTitle = 'Resource Not Found (404)';
        errorMessage = error.error?.message || error.error?.detail || 'The requested resource was not found.';
      } else if (error.status === 409) {
        errorTitle = 'Conflict / Rule Violation (409)';
        errorMessage = error.error?.message || error.error?.detail || 'A business rule violation or state conflict occurred.';
      } else if (error.status >= 500) {
        errorTitle = 'Server Error (500)';
        errorMessage = error.error?.message || error.error?.detail || 'An internal server error occurred. Please try again or contact IT support.';
      } else {
        errorMessage = error.error?.message || error.message || errorMessage;
      }

      toastService.showError(errorMessage, errorTitle);

      return throwError(() => error);
    })
  );
};
