
import { Component, OnInit } from '@angular/core';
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
export class PendingApprovals implements OnInit {

  pendingDCRs: DCRPending[] = [];

  isLoading = false;
  isSubmitting = false;

  errorMessage = '';
  successMessage = '';

  rejectingDcrId: number | null = null;
  rejectionComments = '';

  constructor(private dcrService: DcrService) {}

  ngOnInit(): void {
    this.loadPendingDCRs();
  }

  loadPendingDCRs(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.dcrService.getPendingDCRs()
      .pipe(
        finalize(() => this.isLoading = false)
      )
      .subscribe({
        next: (response) => {
          this.pendingDCRs = response.data ?? [];
        },
        error: (error) => {
          console.error('Pending DCR error:', error);

          this.errorMessage =
            error.error?.message ||
            'Unable to load pending DCRs.';
        }
      });
  }

  acceptDCR(dcr: DCRPending): void {

    if (this.isSubmitting) return;

    const confirmed = window.confirm(
      `Are you sure you want to accept DCR ${dcr.referenceNumber}?`
    );

    if (!confirmed) return;

    this.submitDecision(dcr, 'Approved', null);
  }

  openRejectForm(dcr: DCRPending): void {
    this.rejectingDcrId = dcr.dcrRequestId;
    this.rejectionComments = '';
    this.errorMessage = '';
  }

  cancelReject(): void {
    this.rejectingDcrId = null;
    this.rejectionComments = '';
  }

  rejectDCR(dcr: DCRPending): void {

    const comments = this.rejectionComments.trim();

    if (!comments) {
      this.errorMessage = 'Please enter a rejection reason.';
      return;
    }

    if (this.isSubmitting) return;

    this.submitDecision(dcr, 'Rejected', comments);
  }

  private submitDecision(
    dcr: DCRPending,
    action: 'Approved' | 'Rejected',
    comments: string | null
  ): void {

    this.isSubmitting = true;
    this.errorMessage = '';
    this.successMessage = '';

    this.dcrService.approveOrRejectDCR(
      dcr.dcrRequestId,
      {
        action,
        comments
      }
    )
    .pipe(
      finalize(() => this.isSubmitting = false)
    )
    .subscribe({

      next: (response) => {

        this.successMessage = response.message;

        this.rejectingDcrId = null;
        this.rejectionComments = '';

        // Refresh the approver's pending list.
        this.loadPendingDCRs();
      },

      error: (error) => {

        console.error('Approval action failed:', error);

        this.errorMessage =
          error.error?.message ||
          'Unable to process the approval action.';
      }

    });
  }
}
