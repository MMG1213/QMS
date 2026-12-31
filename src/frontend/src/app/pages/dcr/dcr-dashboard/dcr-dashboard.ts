
import {
  Component,
  OnInit,
  ChangeDetectorRef,
  OnDestroy
} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, Subscription } from 'rxjs';

import {
  DcrService,
  DCRCreatorRequest
} from '../../../services/dcr.service';

type DashboardFilter =
  'All' | 'InProgress' | 'Approved' | 'Rejected';

@Component({
  selector: 'app-dcr-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './dcr-dashboard.html',
  styleUrl: './dcr-dashboard.css'
})
export class DcrDashboard implements OnInit, OnDestroy {

  allRequests: DCRCreatorRequest[] = [];
  filteredRequests: DCRCreatorRequest[] = [];

  isLoading = false;
  errorMessage = '';

  // Always start with All Statuses when entering the DCR dashboard.
  activeFilter: DashboardFilter = 'All';

  searchText = '';
  fromDate = '';
  toDate = '';

  currentPage = 1;
  readonly pageSize = 8;

  private requestSubscription?: Subscription;
  selectedRequest: DCRCreatorRequest | null = null;

  constructor(
    private readonly dcrService: DcrService,
    private readonly cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.activeFilter = 'All';
    this.loadMyRequests();
  }

  ngOnDestroy(): void {
    this.requestSubscription?.unsubscribe();
  }

  loadMyRequests(): void {

    this.requestSubscription?.unsubscribe();

    this.isLoading = true;
    this.errorMessage = '';

    // Keep the All Statuses selection when loading or refreshing.
    this.activeFilter = 'All';

    this.cdr.detectChanges();

    this.requestSubscription = this.dcrService.getMyDCRs()
      .pipe(
        finalize(() => {
          this.isLoading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: response => {

          console.log('My DCR API response:', response);

          this.allRequests = Array.isArray(response?.data)
            ? response.data
            : [];

          this.applyFilters();

          // Ensure the cards and table update immediately.
          this.cdr.detectChanges();
        },

        error: error => {

          console.error(
            'Unable to load my DCR requests',
            error
          );

          this.errorMessage =
            error?.error?.message ||
            'Unable to load your DCR activity. Please refresh and try again.';

          this.allRequests = [];
          this.filteredRequests = [];

          this.cdr.detectChanges();
        }
      });
  }

  private statusKey(
    status: string | null | undefined
  ): string {
    return (status || '')
      .trim()
      .toLowerCase()
      .replace(/[\s_-]/g, '');
  }

  get totalCount(): number {
    return this.allRequests.length;
  }

  get inProgressCount(): number {
    return this.allRequests.filter(request =>
      ['pending', 'submitted', 'inprogress'].includes(
        this.statusKey(request.overallStatus)
      )
    ).length;
  }

  get approvedCount(): number {
    return this.allRequests.filter(request =>
      this.statusKey(request.overallStatus) === 'approved'
    ).length;
  }

  get rejectedCount(): number {
    return this.allRequests.filter(request =>
      this.statusKey(request.overallStatus) === 'rejected'
    ).length;
  }

  selectFilter(filter: DashboardFilter): void {
    this.activeFilter = filter;
    this.applyFilters();
  }

  applyFilters(): void {

    const query = this.searchText.trim().toLowerCase();

    this.filteredRequests = this.allRequests.filter(request => {

      const status = this.statusKey(request.overallStatus);

      const matchesStatus =
        this.activeFilter === 'All' ||

        (
          this.activeFilter === 'InProgress' &&
          ['pending', 'submitted', 'inprogress'].includes(status)
        ) ||

        (
          this.activeFilter === 'Approved' &&
          status === 'approved'
        ) ||

        (
          this.activeFilter === 'Rejected' &&
          status === 'rejected'
        );

      const matchesSearch =
        !query ||
        (request.referenceNumber || '').toLowerCase().includes(query) ||
        (request.documentTitle || '').toLowerCase().includes(query) ||
        (request.documentNo || '').toLowerCase().includes(query) ||
        (request.documentTypeName || '').toLowerCase().includes(query);

      const date = this.dateOnly(
        request.requestDate || request.createdAt
      );

      const matchesDates =
        (!this.fromDate || date >= this.fromDate) &&
        (!this.toDate || date <= this.toDate);

      return matchesStatus && matchesSearch && matchesDates;
    });

    this.currentPage = 1;
  }

  clearFilters(): void {

    this.searchText = '';
    this.fromDate = '';
    this.toDate = '';

    this.activeFilter = 'All';

    this.applyFilters();
  }

  get totalPages(): number {
    return Math.max(
      1,
      Math.ceil(this.filteredRequests.length / this.pageSize)
    );
  }

  get pageRequests(): DCRCreatorRequest[] {

    const start =
      (this.currentPage - 1) * this.pageSize;

    return this.filteredRequests.slice(
      start,
      start + this.pageSize
    );
  }

  get firstRecord(): number {
    return this.filteredRequests.length
      ? (this.currentPage - 1) * this.pageSize + 1
      : 0;
  }

  get lastRecord(): number {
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

  progress(request: DCRCreatorRequest): number {

    if (
      this.statusKey(request.overallStatus) === 'approved'
    ) {
      return 100;
    }

    if (
      !request.totalApprovalLevels ||
      request.totalApprovalLevels <= 0
    ) {
      return 0;
    }

    return Math.max(
      0,
      Math.min(
        100,
        Math.round(
          (
            request.completedApprovalLevels /
            request.totalApprovalLevels
          ) * 100
        )
      )
    );
  }

  statusLabel(status: string): string {

    switch (this.statusKey(status)) {

      case 'pending':
        return 'Pending';

      case 'submitted':
        return 'Submitted';

      case 'inprogress':
        return 'In Progress';

      case 'approved':
        return 'Approved';

      case 'rejected':
        return 'Rejected';

      default:
        return status || 'Unknown';
    }
  }

  statusClass(status: string): string {

    switch (this.statusKey(status)) {

      case 'approved':
        return 'status-approved';

      case 'rejected':
        return 'status-rejected';

      case 'pending':
      case 'submitted':
      case 'inprogress':
        return 'status-progress';

      default:
        return 'status-default';
    }
  }

  dateOnly(
    value: string | null | undefined
  ): string {
    return value ? value.substring(0, 10) : '';
  }

  viewDetails(request: DCRCreatorRequest): void {
    this.selectedRequest = request;
  }

  closeDetails(): void {
    this.selectedRequest = null;
  }

  isRejected(request: DCRCreatorRequest): boolean {
    return this.statusKey(request.overallStatus) === 'rejected';
  }

  isApproved(request: DCRCreatorRequest): boolean {
    return this.statusKey(request.overallStatus) === 'approved';
  }

  rejectionReason(request: DCRCreatorRequest): string {
    return request.rejectionReason ||
      request.approvalStages?.find(stage =>
        (stage.action || '').toLowerCase() === 'rejected'
      )?.comments ||
      'No rejection reason was recorded.';
  }

  approvalTypeLabel(value: string | null | undefined): string {
    const type = (value || '').trim().toLowerCase();
    if (type === 'qmsfinal' || type === 'qms admin') return 'QMS Admin — Final Approval';
    if (type === 'department') return 'Department Approval';
    return value || 'Approval';
  }

  stageLabel(request: DCRCreatorRequest): string {
    if (this.isApproved(request)) return 'Completed';
    if (this.isRejected(request)) return 'Stopped — Rejected';
    if (!request.currentStageOrder) return 'Awaiting workflow';
    const type = (request.currentApprovalType || '').toLowerCase();
    return type.includes('qmsfinal') || type.includes('final')
      ? 'Final Approval'
      : `Level ${request.currentStageOrder}`;
  }

  refresh(): void {
    this.loadMyRequests();
  }
}
