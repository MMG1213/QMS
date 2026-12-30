import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

// Request sent to POST /api/DCR
export interface DCRCreateRequest {
  requestDate: string;
  standard: string;
  requestType: string;
  documentTypeName: string;

  documentId?: number | null;
  documentTitle?: string | null;
  documentNo?: string | null;

  // Revision numbers are stored as integers in the database.
  currentRevisionNumber?: number | null;
  newRevisionNumber?: number | null;

  effectiveDateofImplementation?: string | null;
  processOwnerId?: number | null;

  descriptionBeforechange?: string | null;
  descriptionAfterchange?: string | null;
  reasonforchange?: string | null;

  attachment?: File | null;
}

// Response returned after creating a DCR
export interface DCRCreateResponse {
  success?: boolean;
  message?: string;
  referenceNumber?: string;
}

// Approval history item
export interface DCRApprovalHistory {
  stageOrder: number;
  approverName: string;
  action: string;
  comments?: string | null;
  actionAt: string;
}

// Individual pending DCR
// Properties match the backend DCRPendingDto.
export interface DCRPending {
  dcrRequestId: number;
  referenceNumber: string;
  requestDate: string;

  employeeName: string;
  departmentName: string;

  requestType: string;
  documentTypeName: string;
  standard: string;

  documentNo?: string | null;
  documentTitle?: string | null;

  // Revision numbers are received as integers.
  // Angular HTML will display them in three-digit format.
  currentRevisionNumber?: number | null;
  newRevisionNumber?: number | null;

  effectiveDateofImplementation?: string | null;
  processOwnerName?: string | null;
  approvalDate?: string | null;

  descriptionBeforechange?: string | null;
  descriptionAfterchange?: string | null;
  reasonforchange?: string | null;

  hasAttachment: boolean;
  attachmentFileName?: string | null;

  currentStageOrder: number;
  currentApprovalType: string;

  approvalHistory: DCRApprovalHistory[];

  // Frontend-only value for the QMSFinal date picker.
  effectiveDateInput?: string;
}

// Response returned by GET /api/DCRPending
export interface DCRPendingResponse {
  success: boolean;
  count: number;
  data: DCRPending[];
}

// One approval stage in the creator's complete DCR workflow.
export interface DCRCreatorApprovalStage {
  stageOrder: number;
  approvalType: string;
  approverName: string;
  status: string;
  actionAt: string | null;
  action: string | null;
  comments: string | null;
}

// One DCR raised by the currently logged-in creator.
export interface DCRCreatorRequest {
  dcrRequestId: number;
  referenceNumber: string;
  requestDate: string;
  requestType: string;
  standard: string;
  documentTypeName: string;
  documentNo: string | null;
  documentTitle: string | null;
  departmentName: string;
  overallStatus: string;
  currentStageOrder: number | null;
  currentApprovalType: string | null;
  totalApprovalLevels: number;
  completedApprovalLevels: number;
  createdAt: string;
  approvalStages: DCRCreatorApprovalStage[];
}

// Response returned by GET /api/DCR/MyRequests
export interface DCRCreatorResponse {
  success: boolean;
  count: number;
  data: DCRCreatorRequest[];
}

// Request sent to POST /api/DCRApproval/{dcrRequestId}
export interface DCRApprovalRequest {
  action: 'Approved' | 'Rejected';
  comments?: string | null;
  effectiveDateofImplementation?: string | null;
}

// Response returned after approval/rejection
export interface DCRApprovalResponse {
  success: boolean;
  message: string;
}

export interface DCRCreatorApprovalStage {
  stageOrder: number;
  approvalType: string;
  approverName: string;
  status: string;
  actionAt: string | null;
  action: string | null;
  comments: string | null;
}

export interface DCRCreatorRequest {
  dcrRequestId: number;
  referenceNumber: string;
  requestDate: string;
  requestType: string;
  standard: string;
  documentTypeName: string;
  documentNo: string | null;
  documentTitle: string | null;
  departmentName: string;
  overallStatus: string;
  currentStageOrder: number | null;
  currentApprovalType: string | null;
  totalApprovalLevels: number;
  completedApprovalLevels: number;
  createdAt: string;
  approvalStages: DCRCreatorApprovalStage[];
}

export interface DCRCreatorResponse {
  success: boolean;
  count: number;
  data: DCRCreatorRequest[];
}

@Injectable({
  providedIn: 'root'
})
export class DcrService {

  private readonly apiUrl = 'http://localhost:5193/api';

  constructor(private http: HttpClient) {}

  // Create a new Document Change Request
  // FormData supports normal fields and file upload.
  // Create a new Document Change Request.
  createDCR(
    request: DCRCreateRequest
  ): Observable<DCRCreateResponse> {

    const formData = new FormData();

    formData.append('requestDate', request.requestDate);
    formData.append('standard', request.standard);
    formData.append('requestType', request.requestType);
    formData.append('documentTypeName', request.documentTypeName);

    if (request.documentId != null) {
      formData.append('documentId', String(request.documentId));
    }

    if (request.documentTitle != null) {
      formData.append('documentTitle', request.documentTitle);
    }

    if (request.documentNo != null) {
      formData.append('documentNo', request.documentNo);
    }

    if (request.currentRevisionNumber != null) {
      formData.append(
        'currentRevisionNumber',
        String(request.currentRevisionNumber)
      );
    }

    if (request.newRevisionNumber != null) {
      formData.append(
        'newRevisionNumber',
        String(request.newRevisionNumber)
      );
    }

    if (request.effectiveDateofImplementation) {
      formData.append(
        'effectiveDateofImplementation',
        request.effectiveDateofImplementation
      );
    }

    if (request.processOwnerId != null) {
      formData.append(
        'processOwnerId',
        String(request.processOwnerId)
      );
    }

    if (request.descriptionBeforechange != null) {
      formData.append(
        'descriptionBeforechange',
        request.descriptionBeforechange
      );
    }

    if (request.descriptionAfterchange != null) {
      formData.append(
        'descriptionAfterchange',
        request.descriptionAfterchange
      );
    }

    if (request.reasonforchange != null) {
      formData.append(
        'reasonforchange',
        request.reasonforchange
      );
    }

    if (request.attachment) {
      formData.append(
        'attachment',
        request.attachment,
        request.attachment.name
      );
    }

    return this.http.post<DCRCreateResponse>(
      `${this.apiUrl}/DCR`,
      formData
    );
  }

  // Get pending DCRs assigned to the logged-in approver.
  getPendingDCRs(): Observable<DCRPendingResponse> {
    return this.http.get<DCRPendingResponse>(
      `${this.apiUrl}/DCRPending`
    );
  }

  // Get DCRs submitted by the logged-in creator.
  getMyDCRs(): Observable<DCRCreatorResponse> {
    return this.http.get<DCRCreatorResponse>(
      `${this.apiUrl}/DCR/MyRequests`
    );
  }

  // Approve or reject a DCR.
  approveOrRejectDCR(
    dcrRequestId: number,
    request: DCRApprovalRequest
  ): Observable<DCRApprovalResponse> {
    return this.http.post<DCRApprovalResponse>(
      `${this.apiUrl}/DCRApproval/${dcrRequestId}`,
      request
    );
  }

  // Securely retrieve the attachment as a Blob.
  // HttpClient allows the existing authentication interceptor
  // to attach the JWT authorization header.
  getDCRAttachment(
    dcrRequestId: number
  ): Observable<Blob> {
    return this.http.get(
      `${this.apiUrl}/DCRPending/${dcrRequestId}/attachment`,
      {
        responseType: 'blob'
      }
    );
  }
}
