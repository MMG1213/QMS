
/*import { Component, HostListener, inject } from '@angular/core';
import {
  Router,
  RouterLink,
  RouterOutlet,
  NavigationEnd
} from '@angular/router';
import { filter } from 'rxjs/operators';

import {
  SigninService,
  CurrentUser
} from '../../services/signin.service';

@Component({
  selector: 'app-qms-dashboard',
  standalone: true,
  imports: [RouterOutlet, RouterLink],
  templateUrl: './qms-dashboard.html',
  styleUrl: './qms-dashboard.css'
})
export class QmsDashboardComponent {

  private readonly router = inject(Router);

  private readonly signinService = inject(SigninService);

  private readonly currentUser: CurrentUser | null =
    this.signinService.getCurrentUser();

  readonly tabs: string[] = [
    'MasterList',
    'DCR',
    'Internal Audit',
    'QPI',
    'MRM'
  ];

  readonly userName: string =
    this.currentUser?.fullName ||
    this.currentUser?.employeeId ||
    'QMS User';

  readonly userRole: string =
    this.currentUser?.role || 'User';

  readonly isQmsAdmin: boolean =
    this.userRole === 'QMS Admin';

  profileMenuOpen = false;

  selectedPlaceholderTab: string | null = null;

  constructor() {
    // Clear placeholder selection when browser navigation changes the route.
    this.router.events
      .pipe(filter(event => event instanceof NavigationEnd))
      .subscribe(() => {
        this.selectedPlaceholderTab = null;
      });
  }

  get userInitial(): string {
    return this.userName.trim().charAt(0).toUpperCase() || 'U';
  }

  get activeTab(): string {

    if (this.selectedPlaceholderTab) {
      return this.selectedPlaceholderTab;
    }

    const url = this.router.url;

    if (url.includes('/dcr')) {
      return 'DCR';
    }

    return 'MasterList';
  }

  selectTab(tab: string): void {

    this.closeProfileMenu();

    switch (tab) {

      case 'MasterList':
        this.selectedPlaceholderTab = null;
        void this.router.navigate(['/qms/master-list']);
        break;

      case 'DCR':
        this.selectedPlaceholderTab = null;
        void this.router.navigate(['/qms/dcr']);
        break;

      case 'Internal Audit':
      case 'QPI':
      case 'MRM':
        this.selectedPlaceholderTab = tab;
        break;
    }
  }

  toggleProfileMenu(): void {
    this.profileMenuOpen = !this.profileMenuOpen;
  }

  closeProfileMenu(): void {
    this.profileMenuOpen = false;
  }

  openProfile(): void {
    this.closeProfileMenu();
  }

  openSignupRequests(): void {

    this.closeProfileMenu();

    if (!this.isQmsAdmin) {
      return;
    }

    this.selectedPlaceholderTab = null;

    void this.router.navigate([
      '/qms/admin/manage-permissions'
    ]);
  }

  logout(): void {

    this.closeProfileMenu();

    this.selectedPlaceholderTab = null;

    this.signinService.logout();

    void this.router.navigate(['/']);
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.closeProfileMenu();
  }
}
*/