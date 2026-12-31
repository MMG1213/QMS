import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';

export interface DepartmentOption { id: number; name: string; }

export interface AdminDepartment {
  departmentId: number;
  departmentCode: string;
  departmentName: string;
  departmentHeadName: string | null;
  isActive: boolean;
}

export interface CreateDepartmentRequest {
  departmentCode: string;
  departmentName: string;
  departmentHeadName: string | null;
}

export interface UpdateDepartmentRequest {
  departmentCode: string;
  departmentName: string;
  departmentHeadName: string | null;
}

export interface DepartmentStatusResponse {
  message: string;
  department: AdminDepartment;
}

interface DepartmentApiOption { id: number; deptName: string; }

@Injectable({ providedIn: 'root' })
export class DepartmentService {
  private readonly http = inject(HttpClient);
  private readonly departmentsApiUrl = '/api/departments';
  private readonly adminDepartmentsApiUrl = '/api/admin/departments';
  private readonly adminUsersApiUrl = '/api/admin/users';

  getActiveDepartments(): Observable<DepartmentOption[]> {
    return this.http.get<DepartmentApiOption[]>(`${this.departmentsApiUrl}/active`).pipe(
      map(items => items.map(item => ({ id: item.id, name: item.deptName })))
    );
  }

  getAdminDepartments(): Observable<DepartmentOption[]> {
    return this.http.get<DepartmentApiOption[]>(`${this.adminUsersApiUrl}/departments`).pipe(
      map(items => items.map(item => ({ id: item.id, name: item.deptName })))
    );
  }

  getAllDepartments(): Observable<AdminDepartment[]> {
    return this.http.get<AdminDepartment[]>(this.adminDepartmentsApiUrl);
  }

  createDepartment(request: CreateDepartmentRequest): Observable<DepartmentStatusResponse> {
    return this.http.post<DepartmentStatusResponse>(this.adminDepartmentsApiUrl, request);
  }

  updateDepartment(departmentId: number, request: UpdateDepartmentRequest): Observable<DepartmentStatusResponse> {
    return this.http.put<DepartmentStatusResponse>(`${this.adminDepartmentsApiUrl}/${departmentId}`, request);
  }

  updateDepartmentStatus(departmentId: number, isActive: boolean): Observable<DepartmentStatusResponse> {
    return this.http.patch<DepartmentStatusResponse>(`${this.adminDepartmentsApiUrl}/${departmentId}/status`, { isActive });
  }
}
