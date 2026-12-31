
import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';

import {
  DcrService,
  DCRCreatorRequest
} from '../../../services/dcr.service';

@Component({
  selector: 'app-my-requests',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './my-requests.html',
  styleUrl: './my-requests.css'
})
export class MyRequests implements OnInit {

  allRequests: DCRCreatorRequest[] = [];
  filteredRequests: DCRCreatorRequest[] = [];

  isLoading = false;
  errorMessage = '';

  searchText = '';
  selectedStatus = 'All';
  fromDate = '';
  toDate = '';

  currentPage = 1;
  pageSize = 8;

  constructor(
    private dcrService: DcrService,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.loadMyRequests();
  }

  // ------------------------------------------
  // LOAD MY DCR REQUESTS
  // ------------------------------------------

  loadMyRequests(): void {
    this.isLoading = true;
    this.errorMessage = '';

    this.dcrService.getMyDCRs()
      .pipe(
        finalize(() => {
          this.isLoading = false;
        })
      )
      .subscribe({
        next: (response) => {
          this.allRequests = response?.data ?? [];
          this.applyFilters();
        },
        error: (error) => {
          console.error('Unable to load My DCR Requests:', error);

          this.errorMessage =
            error.error?.message ||
            'Unable to load your DCR requests. Please try again.';

          this.allRequests = [];
          this.filteredRequests = [];
        }
      });
  }

  // ------------------------------------------
  // SUMMARY COUNTS
  // ------------------------------------------

  get totalRequests(): number {
    return this.allRequests.length;
  }

  get inProgressCount(): number {
    return this.allRequests.filter(request => {
      const status = this.normalizeStatus(request.overallStatus);
      return status === 'inprogress' || status === 'submitted';
    }).length;
  }

  get approvedCount(): number {
    return this.allRequests.filter(request =>
      this.normalizeStatus(request.overallStatus) === 'approved'
    ).length;
  }

  get rejectedCount(): number {
    return this.allRequests.filter(request =>
      this.normalizeStatus(request.overallStatus) === 'rejected'
    ).length;
  }

  // ------------------------------------------
  // SEARCH AND FILTERS
  // ------------------------------------------

  applyFilters(): void {
    const search = this.searchText.trim().toLowerCase();

    this.filteredRequests = this.allRequests.filter(request => {
      const matchesSearch =
        !search ||
        (request.referenceNumber || '').toLowerCase().includes(search) ||
        (request.documentTitle || '').toLowerCase().includes(search) ||
        (request.documentNo || '').toLowerCase().includes(search) ||
        (request.documentTypeName || '').toLowerCase().includes(search);

      const status = this.normalizeStatus(request.overallStatus);

      const matchesStatus =
        this.selectedStatus === 'All' ||
        status === this.normalizeStatus(this.selectedStatus);

      const requestDate = this.toDateOnly(
        request.requestDate || request.createdAt
      );

      const matchesFromDate =
        !this.fromDate || requestDate >= this.fromDate;

      const matchesToDate =
        !this.toDate || requestDate <= this.toDate;

      return (
        matchesSearch &&
        matchesStatus &&
        matchesFromDate &&
        matchesToDate
      );
    });

    this.currentPage = 1;
  }

  clearFilters(): void {
    this.searchText = '';
    this.selectedStatus = 'All';
    this.fromDate = '';
    this.toDate = '';

    this.applyFilters();
  }

  // ------------------------------------------
  // PAGINATION
  // ------------------------------------------

  get totalPages(): number {
    return Math.max(
      1,
      Math.ceil(this.filteredRequests.length / this.pageSize)
    );
  }

  get paginatedRequests(): DCRCreatorRequest[] {
    const startIndex = (this.currentPage - 1) * this.pageSize;

    return this.filteredRequests.slice(
      startIndex,
      startIndex + this.pageSize
    );
  }

  get firstRecordNumber(): number {
    return this.filteredRequests.length === 0
      ? 0
      : (this.currentPage - 1) * this.pageSize + 1;
  }

  get lastRecordNumber(): number {
    return Math.min(
      this.currentPage * this.pageSize,
      this.filteredRequests.length
    );
  }

  previousPage(): void {
    if (this.currentPage > 1) {
      this.currentPage--;
    }
  }

  nextPage(): void {
    if (this.currentPage < this.totalPages) {
      this.currentPage++;
    }
  }

  // ------------------------------------------
  // APPROVAL PROGRESS
  // ------------------------------------------

  getProgressPercentage(request: DCRCreatorRequest): number {
    if (!request.totalApprovalLevels) {
      return 0;
    }

    return Math.min(
      100,
      Math.round(
        (request.completedApprovalLevels /
          request.totalApprovalLevels) * 100
      )
    );
  }

  // ------------------------------------------
  // STATUS HELPERS
  // ------------------------------------------

  normalizeStatus(status: string | null | undefined): string {
    return (status || '')
      .replace(/[\s_-]/g, '')
      .toLowerCase();
  }

  getStatusClass(status: string): string {
    switch (this.normalizeStatus(status)) {
      case 'approved':
        return 'status-approved';

      case 'rejected':
        return 'status-rejected';

      case 'inprogress':
        return 'status-progress';

      case 'submitted':
      case 'pending':
        return 'status-pending';

      default:
        return 'status-default';
    }
  }

  getStatusLabel(status: string): string {
    switch (this.normalizeStatus(status)) {
      case 'inprogress':
        return 'In Progress';

      case 'approved':
        return 'Approved';

      case 'rejected':
        return 'Rejected';

      case 'submitted':
        return 'Submitted';

      case 'pending':
        return 'Pending';

      default:
        return status || 'Unknown';
    }
  }

  // ------------------------------------------
  // DATE HELPERS
  // ------------------------------------------

  toDateOnly(value: string | null | undefined): string {
    return value ? value.substring(0, 10) : '';
  }

  // ------------------------------------------
  // VIEW DETAILS
  // ------------------------------------------

  viewDetails(request: DCRCreatorRequest): void {
    this.router.navigate([
      '/qms/dcr/details',
      request.dcrRequestId
    ]);
  }

  // ------------------------------------------
  // REFRESH
  // ------------------------------------------

  refreshRequests(): void {
    this.loadMyRequests();
  }
}
