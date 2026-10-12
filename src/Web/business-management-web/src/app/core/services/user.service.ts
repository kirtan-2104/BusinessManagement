import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiResponse, PagedResult, User, CreateUserRequest, UpdateUserRequest } from '../models/auth.models';

@Injectable({
  providedIn: 'root'
})
export class UserService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/users';

  getUsers(pageNumber = 1, pageSize = 10): Observable<ApiResponse<PagedResult<User>>> {
    const params = new HttpParams()
      .set('pageNumber', pageNumber.toString())
      .set('pageSize', pageSize.toString());

    return this.http.get<ApiResponse<PagedResult<User>>>(this.baseUrl, { params });
  }

  getUserById(id: string): Observable<ApiResponse<User>> {
    return this.http.get<ApiResponse<User>>(`${this.baseUrl}/${id}`);
  }

  createUser(request: CreateUserRequest): Observable<ApiResponse<User>> {
    return this.http.post<ApiResponse<User>>(this.baseUrl, request);
  }

  updateUser(id: string, request: UpdateUserRequest): Observable<ApiResponse<User>> {
    return this.http.put<ApiResponse<User>>(`${this.baseUrl}/${id}`, request);
  }

  setUserStatus(id: string, isActive: boolean): Observable<ApiResponse<boolean>> {
    const params = new HttpParams().set('isActive', isActive.toString());
    return this.http.patch<ApiResponse<boolean>>(`${this.baseUrl}/${id}/status`, null, { params });
  }
}
