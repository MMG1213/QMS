
import {
  Component,
  OnInit,
  ChangeDetectorRef
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';

import {
  DcrService,
  DCRCreateRequest,
  DCRCreateResponse
} from '../../../services/dcr.service';

import {
  MasterListService,
  DocumentType,
  Department,
  MasterListDocument
} from '../../../services/master-list';

import { SigninService } from '../../../services/signin.service';

// Existing document structure for Revision / Obsolete selection
interface ExistingDocumentOption {
  documentId: number;
  documentTitle: string;
  documentNo: string;
  revision: string;
}

@Component({
  selector: 'app-raise-dcr',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule
  ],
  templateUrl: './raise-dcr.html',
  styleUrl: './raise-dcr.css'
})
export class RaiseDcr implements OnInit {

  // ==========================================
  // DROPDOWN DATA
  // ==========================================

  documentTypes: DocumentType[] = [];

  departments: Department[] = [];

  existingDocuments: ExistingDocumentOption[] = [];

  // ==========================================
  // FORM FIELDS
  // ==========================================

  requestDate: string = this.getTodayDate();

  dcrReferenceNumber: string = '';

  departmentName: string = '';
  processOwner: string = '';

  standard: string = '';
  requestType: string = '';
  documentTypeName: string = '';

  documentId: number | null = null;
  selectedDocumentId: number | null = null;

  documentTitle: string = '';
  documentNo: string = '';

  currentRevision: string = '';
  newRevision: string = '';

  effectiveDateOfImplementation: string = '';
  approvalDate: string = '';

  approvalDecision: string = '';
  rejectionReason: string = '';

  descriptionBeforechange: string = '';
  descriptionAfterchange: string = '';
  reasonforchange: string = '';

  attachment: File | null = null;

  // ==========================================
  // LOADING AND SUBMISSION STATES
  // ==========================================

  loadingDocumentTypes: boolean = false;
  loadingDepartments: boolean = false;
  loadingDocuments: boolean = false;

  submitting: boolean = false;

  // ==========================================
  // MESSAGES
  // ==========================================

  successMessage: string = '';
  errorMessage: string = '';

  constructor(
    private dcrService: DcrService,
    private masterListService: MasterListService,
    private signinService: SigninService,
    private cdr: ChangeDetectorRef
  ) {}

  // ==========================================
  // INITIALIZATION
  // ==========================================

  ngOnInit(): void {
    this.loadDocumentTypes();
    this.loadDepartments();
  }

  // ==========================================
  // DATE
  // ==========================================

  getTodayDate(): string {
    const today = new Date();

    const year = today.getFullYear();
    const month = String(today.getMonth() + 1).padStart(2, '0');
    const day = String(today.getDate()).padStart(2, '0');

    return `${year}-${month}-${day}`;
  }

  // ==========================================
  // LOAD DOCUMENT TYPES
  // ==========================================

  loadDocumentTypes(): void {

    this.loadingDocumentTypes = true;

    this.masterListService.getDocumentTypes().subscribe({

      next: (response: DocumentType[]) => {

        this.documentTypes = (response ?? []).filter(
          (type: DocumentType) => type.isActive
        );

        this.loadingDocumentTypes = false;

        this.cdr.detectChanges();
      },

      error: (error: HttpErrorResponse) => {

        console.error('Error loading document types:', error);

        this.errorMessage =
          'Unable to load document types. Please try again.';

        this.loadingDocumentTypes = false;

        this.cdr.detectChanges();
      }
    });
  }

  // ==========================================
  // LOAD DEPARTMENTS AND LOGGED-IN USER DEPARTMENT
  // ==========================================

  loadDepartments(): void {

    this.loadingDepartments = true;
    this.errorMessage = '';

    // Get the currently logged-in user
    const currentUser = this.signinService.getCurrentUser();

    if (!currentUser || currentUser.departmentId == null) {

      this.departmentName = '';
      this.loadingDepartments = false;

      this.errorMessage =
        'Unable to identify your department. Please contact the QMS administrator.';

      this.cdr.detectChanges();

      return;
    }

    // Fetch departments from Master List service
    this.masterListService.getDepartments().subscribe({

      next: (response: Department[]) => {

        this.departments = response ?? [];

        // Match logged-in user's department ID
        const loggedInDepartment = this.departments.find(
          department =>
            Number(department.departmentId) ===
            Number(currentUser.departmentId)
        );

        if (loggedInDepartment) {

          this.departmentName =
            loggedInDepartment.departmentName;

        } else {

          this.departmentName = '';

          this.errorMessage =
            'Your department was not found. Please contact the QMS administrator.';
        }

        this.loadingDepartments = false;

        // Refresh Angular view
        this.cdr.detectChanges();
      },

      error: (error: HttpErrorResponse) => {

        console.error('Error loading departments:', error);

        this.departmentName = '';

        this.loadingDepartments = false;

        this.errorMessage =
          'Unable to load departments. Please try again.';

        this.cdr.detectChanges();
      }
    });
  }

  // ==========================================
  // REQUEST TYPE CONDITIONS
  // ==========================================

  get isExistingDocumentRequest(): boolean {

    return this.requestType === 'Revision' ||
           this.requestType === 'Obsolete';
  }

  get isCurrentRevisionEditable(): boolean {

    return this.requestType === 'Addition';
  }

  get isNewRevisionApplicable(): boolean {

    return this.requestType === 'Revision';
  }

  // ==========================================
  // DEPARTMENT CHANGE
  // ==========================================

  onDepartmentChange(): void {

    // Department is automatically assigned
    // from the logged-in user's account.

    this.onMasterFiltersChange();
  }

  // ==========================================
  // MASTER LIST FILTER CHANGES
  // ==========================================

  onMasterFiltersChange(): void {

    this.existingDocuments = [];

    this.selectedDocumentId = null;
    this.documentId = null;

    this.documentTitle = '';
    this.documentNo = '';

    this.currentRevision = '';
    this.newRevision = '';

    if (!this.isExistingDocumentRequest) {
      return;
    }

    // Find logged-in user's department
    const selectedDepartment = this.departments.find(
      department =>
        department.departmentName === this.departmentName
    );

    // Find selected document type
    const selectedType = this.documentTypes.find(
      type =>
        type.typeName === this.documentTypeName
    );

    // Wait until all required filters are selected
    if (
      !selectedDepartment ||
      !selectedType ||
      !this.standard
    ) {
      return;
    }

    this.loadingDocuments = true;
    this.errorMessage = '';

    // Fetch matching active documents
    this.masterListService.getDocuments(
      selectedType.documentTypeId,
      selectedDepartment.departmentId,
      undefined,
      1,
      100,
      'Active',
      this.standard
    ).subscribe({

      next: (response) => {

        const documents = response.items ?? [];

        this.existingDocuments = documents.map(
          (document: MasterListDocument) => {

            const latestRevision = (document.revisions ?? [])
              .slice()
              .sort(
                (a, b) =>
                  b.revisionNumber - a.revisionNumber
              )[0];

            return {
              documentId: document.documentId,
              documentTitle: document.title,
              documentNo: document.documentNo,
              revision: latestRevision
                ? String(latestRevision.revisionNumber)
                : ''
            };
          }
        );

        this.loadingDocuments = false;

        this.cdr.detectChanges();
      },

      error: (error: HttpErrorResponse) => {

        console.error(
          'Error loading existing documents:',
          error
        );

        this.existingDocuments = [];

        this.errorMessage =
          'Unable to load existing documents. Please try again.';

        this.loadingDocuments = false;

        this.cdr.detectChanges();
      }
    });
  }

  // ==========================================
  // REQUEST TYPE CHANGE
  // ==========================================

  onRequestTypeChange(): void {

    this.selectedDocumentId = null;
    this.documentId = null;

    this.documentTitle = '';
    this.documentNo = '';

    this.currentRevision = '';
    this.newRevision = '';

    if (this.requestType === 'Addition') {

      this.documentTitle = '';
      this.documentNo = '';
      this.currentRevision = '';
      this.newRevision = '';
    }

    this.onMasterFiltersChange();
  }

  // ==========================================
  // EXISTING DOCUMENT SELECTION
  // ==========================================

  onExistingDocumentChange(): void {

    const selected = this.existingDocuments.find(
      document =>
        document.documentId === this.selectedDocumentId
    );

    if (!selected) {

      this.documentId = null;
      this.documentTitle = '';
      this.documentNo = '';
      this.currentRevision = '';
      this.newRevision = '';

      return;
    }

    this.documentId = selected.documentId;

    this.documentTitle = selected.documentTitle;
    this.documentNo = selected.documentNo;

    this.currentRevision = selected.revision;

    if (this.requestType === 'Revision') {

      this.newRevision =
        this.calculateNextRevision(selected.revision);

    } else {

      this.newRevision = '';
    }
  }

  // ==========================================
  // NEXT REVISION CALCULATION
  // ==========================================

  calculateNextRevision(revision: string): string {

    if (!revision) {
      return '';
    }

    const match = revision.match(/^(.*?)(\d+)$/);

    if (!match) {
      return '';
    }

    const prefix = match[1];
    const number = match[2];

    const nextNumber = String(
      Number(number) + 1
    ).padStart(number.length, '0');

    return prefix + nextNumber;
  }

  // ==========================================
  // FILE ATTACHMENT
  // ==========================================

  onFileSelected(event: Event): void {

    const input = event.target as HTMLInputElement;

    const file = input.files?.[0] ?? null;

    if (!file) {
      this.attachment = null;
      return;
    }

    const allowedExtensions = [
      '.pdf',
      '.xls',
      '.xlsx'
    ];

    const fileName = file.name.toLowerCase();

    const isValid = allowedExtensions.some(
      extension => fileName.endsWith(extension)
    );

    if (!isValid) {

      this.errorMessage =
        'Only PDF, XLS and XLSX files are allowed.';

      this.attachment = null;
      input.value = '';

      return;
    }

    this.errorMessage = '';
    this.attachment = file;
  }

  // ==========================================
  // SUBMIT DCR
  // ==========================================

  submitDCR(): void {

    if (this.submitting) {
      return;
    }

    this.successMessage = '';
    this.errorMessage = '';

    // VALIDATIONS

    if (!this.requestDate) {
      this.errorMessage = 'Please select the request date.';
      return;
    }

    if (!this.departmentName.trim()) {
      this.errorMessage = 'Unable to identify your department.';
      return;
    }

    if (!this.standard.trim()) {
      this.errorMessage = 'Please select a standard.';
      return;
    }

    if (!this.requestType) {
      this.errorMessage = 'Please select a request type.';
      return;
    }

    if (!this.documentTypeName) {
      this.errorMessage = 'Please select a document type.';
      return;
    }

    if (
      this.isExistingDocumentRequest &&
      (!this.documentId || this.documentId <= 0)
    ) {
      this.errorMessage = 'Please select an existing document.';
      return;
    }

    if (
      this.requestType === 'Addition' &&
      !this.documentTitle.trim()
    ) {
      this.errorMessage = 'Please enter the document title.';
      return;
    }

    if (
      this.requestType === 'Addition' &&
      !this.documentNo.trim()
    ) {
      this.errorMessage = 'Please enter the document number.';
      return;
    }

    if (
      this.requestType === 'Addition' &&
      !this.currentRevision.trim()
    ) {
      this.errorMessage = 'Please enter the current revision number.';
      return;
    }

    if (
      this.requestType === 'Revision' &&
      !this.newRevision.trim()
    ) {
      this.errorMessage =
        'Unable to calculate the new revision. Please check the selected document revision.';
      return;
    }

    // PREPARE BACKEND REQUEST

    const request: DCRCreateRequest = {

      requestDate: this.requestDate,

      standard: this.standard,

      requestType: this.requestType,

      documentTypeName: this.documentTypeName,

      documentId: this.isExistingDocumentRequest
        ? this.documentId
        : null,

      documentTitle:
        this.documentTitle.trim() || null,

      documentNo:
        this.documentNo.trim() || null,

      descriptionBeforechange:
        this.descriptionBeforechange.trim() || null,

      descriptionAfterchange:
        this.descriptionAfterchange.trim() || null,

      reasonforchange:
        this.reasonforchange.trim() || null
    };

    // API SUBMISSION

    this.submitting = true;

    this.dcrService.createDCR(request).subscribe({

      next: (response: DCRCreateResponse) => {

        console.log(
          'DCR submission response:',
          response
        );

        const submittedReference =
          response.referenceNumber || '';

        this.resetForm();

        this.dcrReferenceNumber = submittedReference;

        this.successMessage = submittedReference
          ? `DCR submitted successfully! Reference Number: ${submittedReference}`
          : 'DCR submitted successfully!';

        this.submitting = false;

        this.cdr.detectChanges();
      },

      error: (error: HttpErrorResponse) => {

        console.error(
          'DCR submission error:',
          error
        );

        const errorBody = error.error as {
          message?: string;
          title?: string;
        } | null;

        this.errorMessage =
          errorBody?.message ||
          errorBody?.title ||
          'Failed to submit DCR. Please try again.';

        this.submitting = false;

        this.cdr.detectChanges();
      }
    });
  }

  // ==========================================
  // RESET FORM
  // ==========================================

  resetForm(): void {

    this.requestDate = this.getTodayDate();

    this.dcrReferenceNumber = '';

    // IMPORTANT:
    // Keep departmentName unchanged.
    // It belongs to the logged-in user.

    this.processOwner = '';

    this.standard = '';
    this.requestType = '';
    this.documentTypeName = '';

    this.documentId = null;
    this.selectedDocumentId = null;

    this.documentTitle = '';
    this.documentNo = '';

    this.currentRevision = '';
    this.newRevision = '';

    this.effectiveDateOfImplementation = '';
    this.approvalDate = '';

    this.approvalDecision = '';
    this.rejectionReason = '';

    this.descriptionBeforechange = '';
    this.descriptionAfterchange = '';
    this.reasonforchange = '';

    this.attachment = null;

    this.existingDocuments = [];

    this.loadingDocuments = false;

    this.successMessage = '';
    this.errorMessage = '';

    this.cdr.detectChanges();
  }
}
