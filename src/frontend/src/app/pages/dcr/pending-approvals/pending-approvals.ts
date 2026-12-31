import {
  Component,
  OnInit,
  OnDestroy,
  ChangeDetectorRef,
  NgZone
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';

import {
  DcrService,
  DCRPending,
  BulkDCRApprovalItem
} from '../../../services/dcr.service';

type DCRStatusFilter = 'All' | 'Pending' | 'Approved' | 'Rejected';

@Component({
  selector: 'app-pending-approvals',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './pending-approvals.html',
  styleUrl: './pending-approvals.css'
})
export class PendingApprovals implements OnInit, OnDestroy {

  pendingDCRs: DCRPending[] = [];

  // GRID FILTER
  selectedStatusFilter: DCRStatusFilter = 'All';

  // SELECTED DCR FOR DETAILS MODAL
  selectedDcr: DCRPending | null = null;
  showDcrModal = false;

  // BULK APPROVAL
  selectedDcrIds: number[] = [];
  isBulkSubmitting = false;
  showBulkApprovalModal = false;

  // Separate dates for every selected DCR.
  bulkEffectiveDates: { [dcrId: number]: string } = {};
  bulkApprovalDates: { [dcrId: number]: string } = {};

  isLoading = false;
  isSubmitting = false;

  errorMessage = '';
  successMessage = '';

  // DATE VALIDATION POPUPS
  showEffectiveDatePopup = false;
  showApprovalDatePopup = false;

  rejectingDcrId: number | null = null;
  rejectionComments = '';

  attachmentLoadingId: number | null = null;

  submittingDcrId: number | null = null;
  submittingAction: 'Approved' | 'Rejected' | null = null;

  // PDF DOWNLOAD TRACKING
  pdfDownloadingIds: number[] = [];

  private successTimer: ReturnType<typeof setTimeout> | null = null;
  private requestInProgress = false;

  constructor(
    private dcrService: DcrService,
    private cdr: ChangeDetectorRef,
    private ngZone: NgZone
  ) {}

  ngOnInit(): void {
    this.loadPendingDCRs();
  }

  ngOnDestroy(): void {

    if (this.successTimer) {
      clearTimeout(this.successTimer);
      this.successTimer = null;
    }

    document.body.style.overflow = '';
  }

  // FILTERED GRID DATA
  get filteredDCRs(): DCRPending[] {

    if (this.selectedStatusFilter === 'All') {
      return this.pendingDCRs;
    }

    return this.pendingDCRs.filter(dcr =>
      dcr.status?.trim().toLowerCase() ===
      this.selectedStatusFilter.toLowerCase()
    );
  }

  // ALL PENDING DCRs THAT THE USER CAN APPROVE.
  get selectableDCRs(): DCRPending[] {

    return this.pendingDCRs.filter(dcr =>
      this.canTakeAction(dcr)
    );
  }

  // SELECTED AND STILL ELIGIBLE DCRs
  get selectedPendingDCRs(): DCRPending[] {

    return this.pendingDCRs.filter(dcr =>
      this.selectedDcrIds.includes(dcr.dcrRequestId) &&
      this.canTakeAction(dcr)
    );
  }

  // STATUS COUNTS
  get pendingCount(): number {

    return this.pendingDCRs.filter(dcr =>
      dcr.status?.trim().toLowerCase() === 'pending'
    ).length;
  }

  get approvedCount(): number {

    return this.pendingDCRs.filter(dcr =>
      dcr.status?.trim().toLowerCase() === 'approved'
    ).length;
  }

  get rejectedCount(): number {

    return this.pendingDCRs.filter(dcr =>
      dcr.status?.trim().toLowerCase() === 'rejected'
    ).length;
  }

  // CHECK WHETHER ALL ELIGIBLE PENDING DCRs ARE SELECTED
  get isAllVisibleSelected(): boolean {

    const eligible = this.selectableDCRs;

    return eligible.length > 0 &&
      eligible.every(dcr =>
        this.selectedDcrIds.includes(dcr.dcrRequestId)
      );
  }

  // LOAD DCRs FROM BACKEND
  loadPendingDCRs(showLoading = true): void {

    if (this.requestInProgress) {
      return;
    }

    this.requestInProgress = true;

    if (showLoading) {
      this.isLoading = true;
    }

    this.errorMessage = '';

    console.time('Pending DCR API + processing');

    this.dcrService.getPendingDCRs()
      .pipe(
        finalize(() => {

          console.timeEnd('Pending DCR API + processing');

          this.ngZone.run(() => {
            this.isLoading = false;
            this.requestInProgress = false;
            this.cdr.detectChanges();
          });
        })
      )
      .subscribe({

        next: response => {

          this.ngZone.run(() => {

            this.pendingDCRs = (response.data ?? []).map(dcr => ({
              ...dcr,
              status: dcr.status || 'Pending',
              canTakeAction: dcr.canTakeAction === true,

              // Existing saved values populate the inputs.
              effectiveDateInput:
                dcr.effectiveDateofImplementation || '',

              approvalDateInput:
                dcr.approvalDate || '',

              // Default safely if an older backend response omits this.
              requiresManualApprovalDate:
                dcr.requiresManualApprovalDate === true
            }));

            // Remove selections for DCRs that are no longer eligible.
            const eligibleIds = this.pendingDCRs
              .filter(dcr => this.canTakeAction(dcr))
              .map(dcr => dcr.dcrRequestId);

            this.selectedDcrIds = this.selectedDcrIds.filter(id =>
              eligibleIds.includes(id)
            );

            console.log(
              'DCR records received:',
              this.pendingDCRs.length
            );

            console.log(
              'Eligible DCRs:',
              eligibleIds.length
            );

            console.log(
              'Inside Angular zone:',
              NgZone.isInAngularZone()
            );

            this.cdr.detectChanges();
          });
        },

        error: error => {

          this.ngZone.run(() => {

            console.error('DCR loading failed:', error);

            this.errorMessage =
              error.error?.message ||
              'Unable to load document change requests. Please try again.';

            this.cdr.detectChanges();
          });
        }
      });
  }

  // SELECT OR DESELECT ONE DCR
  toggleDcrSelection(dcr: DCRPending, checked: boolean): void {

    if (!this.canTakeAction(dcr)) {
      return;
    }

    if (checked) {

      if (!this.selectedDcrIds.includes(dcr.dcrRequestId)) {
        this.selectedDcrIds = [
          ...this.selectedDcrIds,
          dcr.dcrRequestId
        ];
      }

    } else {

      this.selectedDcrIds = this.selectedDcrIds.filter(
        id => id !== dcr.dcrRequestId
      );
    }
  }

  // SELECT OR DESELECT ALL ELIGIBLE PENDING DCRs
  toggleSelectAll(checked: boolean): void {

    const eligibleIds = this.selectableDCRs.map(
      dcr => dcr.dcrRequestId
    );

    if (checked) {

      this.selectedDcrIds = Array.from(
        new Set([
          ...this.selectedDcrIds,
          ...eligibleIds
        ])
      );

    } else {

      this.selectedDcrIds = this.selectedDcrIds.filter(
        id => !eligibleIds.includes(id)
      );
    }
  }

  // CHECK WHETHER A DCR IS SELECTED
  isDcrSelected(dcrId: number): boolean {
    return this.selectedDcrIds.includes(dcrId);
  }

  // CLEAR BULK SELECTION
  clearBulkSelection(): void {

    this.selectedDcrIds = [];
    this.bulkEffectiveDates = {};
    this.bulkApprovalDates = {};
    this.errorMessage = '';
  }

  // OPEN DCR DETAILS MODAL
  openDcrModal(dcr: DCRPending): void {

    this.selectedDcr = dcr;
    this.showDcrModal = true;

    this.rejectingDcrId = null;
    this.rejectionComments = '';
    this.errorMessage = '';

    this.selectedDcr.effectiveDateInput =
      this.selectedDcr.effectiveDateofImplementation || '';

    this.selectedDcr.approvalDateInput =
      this.selectedDcr.approvalDate || '';

    document.body.style.overflow = 'hidden';
  }

  // CLOSE DCR DETAILS MODAL
  closeDcrModal(): void {

    if (this.isSubmitting || this.isBulkSubmitting) {
      return;
    }

    this.showDcrModal = false;
    this.selectedDcr = null;

    this.rejectingDcrId = null;
    this.rejectionComments = '';

    document.body.style.overflow = '';
  }

  // IDENTIFY QMS FINAL APPROVAL
  isQmsFinal(dcr: DCRPending): boolean {

    return dcr.currentApprovalType?.trim().toLowerCase()
      === 'qmsfinal';
  }

  // CHECK WHETHER APPROVAL DATE MUST BE ENTERED MANUALLY
  requiresManualApprovalDate(dcr: DCRPending): boolean {

    return this.isQmsFinal(dcr) &&
      dcr.requiresManualApprovalDate === true;
  }

  // CHECK WHETHER CURRENT USER CAN TAKE ACTION
  canTakeAction(dcr: DCRPending): boolean {

    return dcr.canTakeAction === true &&
      dcr.status?.trim().toLowerCase() === 'pending';
  }

  // STATUS CSS CLASS
  getStatusClass(status: string): string {

    switch (status?.trim().toLowerCase()) {

      case 'approved':
        return 'status-approved';

      case 'rejected':
        return 'status-rejected';

      default:
        return 'status-pending';
    }
  }

  // CLOSE EFFECTIVE DATE VALIDATION POPUP
  closeEffectiveDatePopup(): void {
    this.showEffectiveDatePopup = false;
  }

  // CLOSE APPROVAL DATE VALIDATION POPUP
  closeApprovalDatePopup(): void {
    this.showApprovalDatePopup = false;
  }

  // ACCEPT ONE DCR
  acceptDCR(dcr: DCRPending): void {

    if (
      this.isSubmitting ||
      this.isBulkSubmitting ||
      !this.canTakeAction(dcr)
    ) {
      return;
    }

    let effectiveDate: string | null = null;
    let approvalDate: string | null = null;

    if (this.isQmsFinal(dcr)) {

      effectiveDate =
        dcr.effectiveDateInput?.trim() || null;

      if (!effectiveDate) {
        this.errorMessage = '';
        this.showEffectiveDatePopup = true;
        return;
      }

      // Approval Date is manually entered only when
      // the workflow has no Department Head approval stage.
      if (this.requiresManualApprovalDate(dcr)) {

        approvalDate =
          dcr.approvalDateInput?.trim() || null;

        if (!approvalDate) {
          this.errorMessage = '';
          this.showApprovalDatePopup = true;
          return;
        }
      }
    }

    const confirmed = window.confirm(
      `Are you sure you want to approve DCR ${dcr.referenceNumber}?`
    );

    if (!confirmed) {
      return;
    }

    this.submitDecision(
      dcr,
      'Approved',
      null,
      effectiveDate,
      approvalDate
    );
  }

  // OPEN REJECTION FORM
  openRejectForm(dcr: DCRPending): void {

    if (
      this.isSubmitting ||
      this.isBulkSubmitting ||
      !this.canTakeAction(dcr)
    ) {
      return;
    }

    this.rejectingDcrId = dcr.dcrRequestId;
    this.rejectionComments = '';

    this.errorMessage = '';
    this.clearSuccessMessage();
  }

  // CANCEL REJECTION
  cancelReject(): void {

    if (this.isSubmitting) {
      return;
    }

    this.rejectingDcrId = null;
    this.rejectionComments = '';
    this.errorMessage = '';
  }

  // REJECT ONE DCR
  rejectDCR(dcr: DCRPending): void {

    if (
      this.isSubmitting ||
      this.isBulkSubmitting ||
      !this.canTakeAction(dcr)
    ) {
      return;
    }

    const comments = this.rejectionComments.trim();

    if (!comments) {
      this.errorMessage =
        'Please enter a rejection reason before submitting.';
      return;
    }

    this.submitDecision(
      dcr,
      'Rejected',
      comments,
      null,
      null
    );
  }

  // OPEN BULK APPROVAL
  openBulkApproval(): void {

    if (this.isSubmitting || this.isBulkSubmitting) {
      return;
    }

    const selected = this.selectedPendingDCRs;

    if (selected.length === 0) {
      this.errorMessage =
        'Please select at least one pending DCR.';
      return;
    }

    this.errorMessage = '';

    // Check whether at least one selected DCR is at QMS Final.
    const hasQmsFinal = selected.some(dcr =>
      this.isQmsFinal(dcr)
    );

    if (hasQmsFinal) {

      this.bulkEffectiveDates = {};
      this.bulkApprovalDates = {};

      selected.forEach(dcr => {

        if (this.isQmsFinal(dcr)) {

          this.bulkEffectiveDates[dcr.dcrRequestId] =
            dcr.effectiveDateInput ||
            dcr.effectiveDateofImplementation ||
            '';

          if (this.requiresManualApprovalDate(dcr)) {

            this.bulkApprovalDates[dcr.dcrRequestId] =
              dcr.approvalDateInput ||
              dcr.approvalDate ||
              '';
          }
        }
      });

      this.showBulkApprovalModal = true;
      document.body.style.overflow = 'hidden';

      return;
    }

    // Department approval can proceed directly.
    const confirmed = window.confirm(
      `Are you sure you want to approve ${selected.length} selected DCR(s)?`
    );

    if (confirmed) {
      this.submitBulkApproval();
    }
  }

  // CLOSE BULK APPROVAL MODAL
  closeBulkApprovalModal(): void {

    if (this.isBulkSubmitting) {
      return;
    }

    this.showBulkApprovalModal = false;
    this.bulkEffectiveDates = {};
    this.bulkApprovalDates = {};

    document.body.style.overflow = '';
  }

  // CONFIRM QMS FINAL BULK APPROVAL
  confirmBulkApproval(): void {

    if (this.isBulkSubmitting || this.isSubmitting) {
      return;
    }

    const selected = this.selectedPendingDCRs;

    if (selected.length === 0) {
      this.errorMessage =
        'No eligible pending DCRs are selected.';
      return;
    }

    // Every QMS Final DCR must have its own Effective Date.
    const missingEffectiveDate = selected.find(dcr =>
      this.isQmsFinal(dcr) &&
      !this.bulkEffectiveDates[dcr.dcrRequestId]?.trim()
    );

    if (missingEffectiveDate) {
      this.errorMessage =
        `Please select the effective date for ${missingEffectiveDate.referenceNumber}.`;
      return;
    }

    // Approval Date is additionally required only when
    // that DCR has no Department Head approval stage.
    const missingApprovalDate = selected.find(dcr =>
      this.requiresManualApprovalDate(dcr) &&
      !this.bulkApprovalDates[dcr.dcrRequestId]?.trim()
    );

    if (missingApprovalDate) {
      this.errorMessage =
        `Please select the approval date for ${missingApprovalDate.referenceNumber}.`;
      return;
    }

    const confirmed = window.confirm(
      `You are about to approve ${selected.length} DCR(s). Continue?`
    );

    if (!confirmed) {
      return;
    }

    this.submitBulkApproval();
  }

  // SEND BULK APPROVAL REQUEST TO BACKEND
  private submitBulkApproval(): void {

    if (this.isBulkSubmitting || this.isSubmitting) {
      return;
    }

    const selected = this.selectedPendingDCRs;

    if (selected.length === 0) {
      return;
    }

    const requests: BulkDCRApprovalItem[] = selected.map(dcr => {

      const item: BulkDCRApprovalItem = {
        dcrRequestId: dcr.dcrRequestId
      };

      if (this.isQmsFinal(dcr)) {

        item.effectiveDateofImplementation =
          this.bulkEffectiveDates[dcr.dcrRequestId];

        // Send Approval Date only when manual entry is required.
        if (this.requiresManualApprovalDate(dcr)) {

          item.approvalDate =
            this.bulkApprovalDates[dcr.dcrRequestId];
        }
      }

      return item;
    });

    this.isBulkSubmitting = true;
    this.errorMessage = '';
    this.clearSuccessMessage();

    this.dcrService.bulkApproveDCR({ requests })
      .pipe(
        finalize(() => {

          this.ngZone.run(() => {
            this.isBulkSubmitting = false;
            this.cdr.detectChanges();
          });
        })
      )
      .subscribe({

        next: response => {

          this.ngZone.run(() => {

            const approved = response.approvedCount ?? 0;
            const failed = response.failedCount ?? 0;

            this.successMessage =
              `${approved} DCR(s) approved successfully.`;

            if (failed > 0) {

              const failedDetails = (response.data ?? [])
                .filter(item => !item.success)
                .map(item =>
                  `DCR ID ${item.dcrRequestId}: ${item.message}`
                )
                .join(' | ');

              this.errorMessage =
                `${failed} DCR(s) could not be approved. ${failedDetails}`;
            }

            // Identify successfully approved QMS Final DCRs.
            const successfulIds = new Set(
              (response.data ?? [])
                .filter(item => item.success)
                .map(item => item.dcrRequestId)
            );

            const successfullyFinalApproved = selected.filter(dcr =>
              this.isQmsFinal(dcr) &&
              successfulIds.has(dcr.dcrRequestId)
            );

            this.selectedDcrIds = [];
            this.bulkEffectiveDates = {};
            this.bulkApprovalDates = {};
            this.showBulkApprovalModal = false;

            document.body.style.overflow = '';

            this.startSuccessTimer();

            this.cdr.detectChanges();

            // Automatically download PDFs for successful QMS Final approvals.
            // A short delay separates multiple browser download requests.
            successfullyFinalApproved.forEach((dcr, index) => {

              window.setTimeout(() => {
                this.downloadDcrPdf(dcr, true);
              }, index * 1000);

            });

            this.loadPendingDCRs();
          });
        },

        error: error => {

          this.ngZone.run(() => {

            console.error('Bulk approval failed:', error);

            this.errorMessage =
              error.error?.message ||
              'Unable to process bulk approval. Please try again.';

            this.cdr.detectChanges();
          });
        }
      });
  }

  // SUBMIT INDIVIDUAL APPROVAL OR REJECTION
  private submitDecision(
    dcr: DCRPending,
    action: 'Approved' | 'Rejected',
    comments: string | null,
    effectiveDate: string | null,
    approvalDate: string | null
  ): void {

    if (this.isSubmitting || this.isBulkSubmitting) {
      return;
    }

    this.isSubmitting = true;
    this.submittingDcrId = dcr.dcrRequestId;
    this.submittingAction = action;

    this.errorMessage = '';
    this.clearSuccessMessage();

    const request: {
      action: 'Approved' | 'Rejected';
      comments: string | null;
      effectiveDateofImplementation?: string;
      approvalDate?: string;
    } = {
      action,
      comments
    };

    if (
      action === 'Approved' &&
      this.isQmsFinal(dcr) &&
      effectiveDate
    ) {
      request.effectiveDateofImplementation = effectiveDate;
    }

    // Send Approval Date only for QMS Final workflows
    // without a Department Head approval stage.
    if (
      action === 'Approved' &&
      this.requiresManualApprovalDate(dcr) &&
      approvalDate
    ) {
      request.approvalDate = approvalDate;
    }

    this.dcrService.approveOrRejectDCR(
      dcr.dcrRequestId,
      request
    )
    .pipe(
      finalize(() => {

        this.ngZone.run(() => {
          this.isSubmitting = false;
          this.submittingDcrId = null;
          this.submittingAction = null;
          this.cdr.detectChanges();
        });
      })
    )
    .subscribe({

      next: response => {

        this.ngZone.run(() => {

          const actionText =
            action === 'Approved' ? 'approved' : 'rejected';

          this.successMessage =
            response.message ||
            `DCR ${dcr.referenceNumber} ${actionText} successfully.`;

          this.rejectingDcrId = null;
          this.rejectionComments = '';

          this.showDcrModal = false;
          this.selectedDcr = null;

          document.body.style.overflow = '';

          this.startSuccessTimer();

          this.cdr.detectChanges();

          // Automatically download PDF only after QMS Final approval.
          if (action === 'Approved' && this.isQmsFinal(dcr)) {
            this.downloadDcrPdf(dcr, true);
          }

          this.loadPendingDCRs();
        });
      },

      error: error => {

        this.ngZone.run(() => {

          console.error('DCR approval action failed:', error);

          this.errorMessage =
            error.error?.message ||
            `Unable to ${action === 'Approved' ? 'approve' : 'reject'} this DCR. Please try again.`;

          this.cdr.detectChanges();
        });
      }
    });
  }

  // DOWNLOAD DCR PDF
  downloadDcrPdf(dcr: DCRPending, automatic = false): void {

    if (this.pdfDownloadingIds.includes(dcr.dcrRequestId)) {
      return;
    }

    this.errorMessage = '';

    this.pdfDownloadingIds = [
      ...this.pdfDownloadingIds,
      dcr.dcrRequestId
    ];

    this.dcrService.getDCRPdf(dcr.dcrRequestId)
      .pipe(
        finalize(() => {

          this.ngZone.run(() => {

            this.pdfDownloadingIds =
              this.pdfDownloadingIds.filter(
                id => id !== dcr.dcrRequestId
              );

            this.cdr.detectChanges();
          });
        })
      )
      .subscribe({

        next: blob => {

          this.ngZone.run(() => {

            if (!blob || blob.size === 0) {

              this.errorMessage =
                `The PDF for ${dcr.referenceNumber} is empty or unavailable.`;

              this.cdr.detectChanges();
              return;
            }

            const objectUrl = URL.createObjectURL(blob);

            const link = document.createElement('a');

            const safeReferenceNumber =
              (dcr.referenceNumber || `DCR-${dcr.dcrRequestId}`)
                .replace(/[<>:"/\\|?*]/g, '_');

            link.href = objectUrl;
            link.download = `${safeReferenceNumber}.pdf`;

            document.body.appendChild(link);
            link.click();
            document.body.removeChild(link);

            window.setTimeout(() => {
              URL.revokeObjectURL(objectUrl);
            }, 60000);

            if (automatic) {

              this.successMessage =
                `DCR ${dcr.referenceNumber} approved successfully. PDF download started.`;

              this.startSuccessTimer();
            }

            this.cdr.detectChanges();
          });
        },

        error: error => {

          this.ngZone.run(() => {

            console.error(
              `PDF download failed for DCR ${dcr.referenceNumber}:`,
              error
            );

            if (automatic) {

              this.errorMessage =
                `DCR ${dcr.referenceNumber} was approved, but its PDF could not be downloaded. Please use Download PDF to try again.`;

            } else {

              this.errorMessage =
                error.error?.message ||
                `Unable to download the PDF for DCR ${dcr.referenceNumber}. Please try again.`;
            }

            this.cdr.detectChanges();
          });
        }
      });
  }

  // VIEW / DOWNLOAD ATTACHMENT
  openAttachment(dcr: DCRPending): void {

    if (this.attachmentLoadingId !== null) {
      return;
    }

    this.errorMessage = '';

    const fileName =
      dcr.attachmentFileName || 'DCR-Attachment';

    const extension =
      fileName.split('.').pop()?.toLowerCase();

    const isPdf = extension === 'pdf';

    let pdfWindow: Window | null = null;

    if (isPdf) {

      pdfWindow = window.open('', '_blank');

      if (!pdfWindow) {
        this.errorMessage =
          'Please allow pop-ups in your browser to view the PDF attachment.';
        return;
      }

      pdfWindow.opener = null;
      pdfWindow.document.title = 'Loading DCR attachment...';

      pdfWindow.document.body.innerHTML =
        '<p style="font-family:Arial;padding:20px;">Loading attachment...</p>';
    }

    this.attachmentLoadingId = dcr.dcrRequestId;

    this.dcrService.getDCRAttachment(dcr.dcrRequestId)
      .pipe(
        finalize(() => {

          this.ngZone.run(() => {
            this.attachmentLoadingId = null;
            this.cdr.detectChanges();
          });
        })
      )
      .subscribe({

        next: blob => {

          const objectUrl = URL.createObjectURL(blob);

          if (isPdf && pdfWindow) {

            pdfWindow.location.href = objectUrl;

            window.setTimeout(() => {
              URL.revokeObjectURL(objectUrl);
            }, 60000);

          } else {

            const link = document.createElement('a');

            link.href = objectUrl;
            link.download = fileName;

            document.body.appendChild(link);
            link.click();
            document.body.removeChild(link);

            window.setTimeout(() => {
              URL.revokeObjectURL(objectUrl);
            }, 60000);
          }
        },

        error: error => {

          this.ngZone.run(() => {

            console.error('Attachment loading failed:', error);

            if (pdfWindow && !pdfWindow.closed) {
              pdfWindow.close();
            }

            this.errorMessage =
              error.error?.message ||
              'Unable to open the DCR attachment. Please try again.';

            this.cdr.detectChanges();
          });
        }
      });
  }

  // SUCCESS MESSAGE AUTO DISMISS
  private startSuccessTimer(): void {

    this.clearSuccessMessage();

    this.successTimer = setTimeout(() => {

      this.ngZone.run(() => {
        this.successMessage = '';
        this.successTimer = null;
        this.cdr.detectChanges();
      });

    }, 6000);
  }

  clearSuccessMessage(): void {

    if (this.successTimer) {
      clearTimeout(this.successTimer);
      this.successTimer = null;
    }

    this.successMessage = '';
  }
}