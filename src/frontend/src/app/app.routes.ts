
import { Routes } from '@angular/router';

import { Login } from './components/login/login';
import { MasterListComponent } from './pages/qms-dashboard/master-list/master-list';
import { MyProfileComponent } from './pages/my-profile/my-profile';

// DCR components
import { DcrLayout } from './pages/dcr/dcr-layout/dcr-layout';
import { DcrDashboard } from './pages/dcr/dcr-dashboard/dcr-dashboard';
import { RaiseDcr } from './pages/dcr/raise-dcr/raise-dcr';
import { MyRequests } from './pages/dcr/my-requests/my-requests';
import { PendingApprovals } from './pages/dcr/pending-approvals/pending-approvals';
import { DcrDetails } from './pages/dcr/dcr-details/dcr-details';

// Admin component
import { AdminSignupRequestsComponent } from './components/admin-requests/admin-requests';

// Guards
import { authGuard } from './guards/signin.guard';
import { qmsAdminGuard } from './guards/qms-admin.guard';

export const routes: Routes = [
  {
    path: '',
    component: Login
  },

  // MasterListComponent becomes the global QMS shell
  {
    path: 'qms',
    component: MasterListComponent,
    canActivate: [authGuard],
    children: [
      {
        path: 'master-list',
        redirectTo: '',
        pathMatch: 'full'
      },

      { path: 'profile', component: MyProfileComponent },

      // DCR
      {
        path: 'dcr',
        component: DcrLayout,
        children: [
          { path: '', component: DcrDashboard },
          { path: 'raise', component: RaiseDcr },
          { path: 'my-requests', component: MyRequests },
          { path: 'pending-approvals', component: PendingApprovals },
          { path: 'details/:id', component: DcrDetails }
        ]
      },

      // QMS Admin
      {
        path: 'admin/manage-permissions',
        canActivate: [qmsAdminGuard],
        children: [
          {
            path: '',
            redirectTo: 'manage-signup-requests',
            pathMatch: 'full'
          },
          {
            path: 'manage-signup-requests',
            component: AdminSignupRequestsComponent,
            data: { adminTab: 'requests' }
          },
          {
            path: 'manage-user-access',
            component: AdminSignupRequestsComponent,
            data: { adminTab: 'access' }
          },
          {
            path: 'manage-departments',
            component: AdminSignupRequestsComponent,
            data: { adminTab: 'departments' }
          },
          {
            path: 'manage-document-types',
            component: AdminSignupRequestsComponent,
            data: { adminTab: 'documentTypes' }
          },
          {
            path: 'dcr-approval-mappings',
            component: AdminSignupRequestsComponent,
            data: { adminTab: 'approvalMappings' }
          }
        ]
      }
    ]
  },

  // Legacy URL
  {
    path: 'qms/admin/signup-requests',
    redirectTo: 'qms/admin/manage-permissions/manage-signup-requests',
    pathMatch: 'full'
  },

  {
    path: '**',
    redirectTo: ''
  }
];
