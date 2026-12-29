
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
  DCRPending
} from '../../../services/dcr.service';

@Component({
  selector: 'app-pending-approvals',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './pending-approvals.html',
  styleUrl: './pending-approvals.css'
})
export class PendingApprovals implements OnInit, OnDestroy {

  pendingDCRs: DCRPending[] = [];

  isLoading = false;
  isSubmitting = false;

  errorMessage = '';
  successMessage = '';

  // EFFECTIVE DATE VALIDATION POPUP
  showEffectiveDatePopup = false;

  rejectingDcrId: number | null = null;
  rejectionComments = '';

  attachmentLoadingId: number | null = null;

  submittingDcrId: number | null = null;
  submittingAction: 'Approved' | 'Rejected' | null = null;

  private successTimer: ReturnType<typeof setTimeout> | null = null;
  private requestInProgress = false;

  constructor(
    private dcrService: DcrService,
    private cdr: ChangeDetectorRef,
    private ngZone: NgZone
  ) {}

  // INITIAL LOAD
  ngOnInit(): void {
    this.loadPendingDCRs();
  }

  // CLEAN UP TIMERS
  ngOnDestroy(): void {
    if (this.successTimer) {
      clearTimeout(this.successTimer);
      this.successTimer = null;
    }
  }

  // LOAD PENDING DCRs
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
        next: (response) => {

          this.ngZone.run(() => {

            this.pendingDCRs = (response.data ?? []).map(dcr => ({
              ...dcr,
              effectiveDateInput:
                dcr.effectiveDateofImplementation || ''
            }));

            console.log(
              'Pending DCR records received:',
              this.pendingDCRs.length
            );

            console.log(
              'Inside Angular zone:',
              NgZone.isInAngularZone()
            );

            this.cdr.detectChanges();
          });
        },

        error: (error) => {

          this.ngZone.run(() => {

            console.error('Pending DCR loading failed:', error);

            this.errorMessage =
              error.error?.message ||
              'Unable to load pending document change requests. Please try again.';

            this.cdr.detectChanges();
          });
        }
      });
  }

  // IDENTIFY QMS FINAL APPROVAL
  isQmsFinal(dcr: DCRPending): boolean {
    return dcr.currentApprovalType?.trim().toLowerCase()
      === 'qmsfinal';
  }

  // CLOSE EFFECTIVE DATE VALIDATION POPUP
  closeEffectiveDatePopup(): void {
    this.showEffectiveDatePopup = false;
  }

  // ACCEPT DCR
  acceptDCR(dcr: DCRPending): void {

    if (this.isSubmitting) {
      return;
    }

    let effectiveDate: string | null = null;

    if (this.isQmsFinal(dcr)) {

      effectiveDate = dcr.effectiveDateInput?.trim() || null;

      if (!effectiveDate) {

        this.errorMessage = '';
        this.showEffectiveDatePopup = true;

        return;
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
      effectiveDate
    );
  }

  // OPEN REJECTION FORM
  openRejectForm(dcr: DCRPending): void {

    if (this.isSubmitting) {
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

  // REJECT DCR
  rejectDCR(dcr: DCRPending): void {

    if (this.isSubmitting) {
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
      null
    );
  }

  // SUBMIT APPROVAL OR REJECTION
  private submitDecision(
    dcr: DCRPending,
    action: 'Approved' | 'Rejected',
    comments: string | null,
    effectiveDate: string | null
  ): void {

    if (this.isSubmitting) {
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
      next: (response) => {

        this.ngZone.run(() => {

          const actionText =
            action === 'Approved' ? 'approved' : 'rejected';

          this.successMessage =
            response.message ||
            `DCR ${dcr.referenceNumber} ${actionText} successfully.`;

          this.rejectingDcrId = null;
          this.rejectionComments = '';

          this.startSuccessTimer();

          this.cdr.detectChanges();

          // Refresh after successful approval/rejection.
          this.loadPendingDCRs();
        });
      },

      error: (error) => {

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
        next: (blob) => {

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

        error: (error) => {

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

  private clearSuccessMessage(): void {

    if (this.successTimer) {
      clearTimeout(this.successTimer);
      this.successTimer = null;
    }

    this.successMessage = '';
  }
}
