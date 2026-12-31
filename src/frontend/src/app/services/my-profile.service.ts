import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface MyProfile {
  userId: number;
  employeeId: string;
  fullName: string;
  email: string;
  role: string;
  departmentId: number | null;
  departmentName: string | null;
  departmentHeadName: string | null;
  hasProfilePhoto: boolean;
  inAppNotifications: boolean;
  theme: 'System' | 'Light' | 'Dark' | string;
}

export interface UpdateMyProfileDetailsRequest {
  fullName: string;
  email: string;
}

export interface UpdateMyProfilePreferencesRequest {
  inAppNotifications: boolean;
  theme: 'System' | 'Light' | 'Dark';
}

@Injectable({ providedIn: 'root' })
export class MyProfileService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api/my-profile';

  getProfile(): Observable<MyProfile> {
    return this.http.get<MyProfile>(this.apiUrl);
  }

  updateDetails(request: UpdateMyProfileDetailsRequest): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.apiUrl}/details`, request);
  }

  updatePreferences(request: UpdateMyProfilePreferencesRequest): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.apiUrl}/preferences`, request);
  }

  getPhoto(): Observable<Blob> {
    return this.http.get(`${this.apiUrl}/photo`, { responseType: 'blob' });
  }

  uploadPhoto(file: File): Observable<{ message: string }> {
    const formData = new FormData();
    formData.append('photo', file);
    return this.http.post<{ message: string }>(`${this.apiUrl}/photo`, formData);
  }

  deletePhoto(): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(`${this.apiUrl}/photo`);
  }
}
