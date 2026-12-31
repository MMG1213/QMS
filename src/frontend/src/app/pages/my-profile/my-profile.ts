import { CommonModule } from '@angular/common';
import { Component, OnDestroy, ChangeDetectorRef, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { MyProfile, MyProfileService } from '../../services/my-profile.service';

@Component({
  selector: 'app-my-profile',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './my-profile.html',
  styleUrl: './my-profile.css'
})
export class MyProfileComponent implements OnInit, OnDestroy {
  private readonly profileService = inject(MyProfileService);
  private readonly router = inject(Router);
  private readonly cdr = inject(ChangeDetectorRef);

  profile: MyProfile | null = null;
  selectedTheme: 'System' | 'Light' | 'Dark' = 'System';
  inAppNotifications = true;
  photoUrl: string | null = null;
  selectedFile: File | null = null;
  isLoading = true;
  isSaving = false;
  isUploading = false;
  isSavingDetails = false;
  isEditingDetails = false;
  detailsDraft = { fullName: '', employeeId: '',email: '' };
  errorMessage = '';
  successMessage = '';

  ngOnInit(): void {
    this.loadProfile();
  }

  ngOnDestroy(): void {
    this.releasePhotoUrl();
  }

  get initials(): string {
    const name = this.profile?.fullName?.trim() ?? '';
    return name.split(/\s+/).filter(Boolean).slice(0, 2).map(part => part[0]).join('').toUpperCase() || 'U';
  }

  get formattedToday(): string {
    const now = new Date();
    const day = String(now.getDate()).padStart(2, '0');
    const month = String(now.getMonth() + 1).padStart(2, '0');
    return `${day}/${month}/${now.getFullYear()}`;
  }

  loadProfile(): void {
    console.log('[MyProfile] Loading profile started');

    this.isLoading = true;
    this.errorMessage = '';
    this.successMessage = '';

    this.profileService.getProfile().subscribe({
      next: profile => {
        console.log('[MyProfile] API response:', profile);

        this.profile = profile;
        this.detailsDraft = {
          fullName: profile.fullName || '',
          employeeId: profile.employeeId || '',
          email: profile.email || ''
        };
        this.inAppNotifications = profile.inAppNotifications;
        this.selectedTheme = this.isTheme(profile.theme)
          ? profile.theme
          : 'System';

        this.isLoading = false;

        this.applyTheme(this.selectedTheme);

        this.cdr.detectChanges();

        console.log('[MyProfile] Loading completed');

        if (profile.hasProfilePhoto) {
          this.loadPhoto();
        }
      },

      error: error => {
        console.error('[MyProfile] API error:', error);

        this.errorMessage =
          error?.error?.message ||
          error?.message ||
          'Unable to load your profile. Please try again.';

        this.isLoading = false;
        this.cdr.detectChanges();
      },

      complete: () => {
        console.log('[MyProfile] API subscription completed');
      }
    });
  }

  startEditingDetails(): void {
    if (!this.profile) return;

    this.detailsDraft = {
      fullName: this.profile.fullName || '',
      employeeId: this.profile.employeeId || '',
      email: this.profile.email || ''
    };

    this.isEditingDetails = true;
    this.errorMessage = '';
    this.successMessage = '';
  }

  cancelEditingDetails(): void {
    if (!this.profile) return;

    this.detailsDraft = {
      fullName: this.profile.fullName || '',
      employeeId: this.profile.employeeId || '',
      email: this.profile.email || ''
    };

    this.isEditingDetails = false;
    this.errorMessage = '';
  }

  saveDetails(): void {
    const fullName = this.detailsDraft.fullName.trim();
    const employeeId = this.detailsDraft.employeeId.trim();
    const email = this.detailsDraft.email.trim().toLowerCase();
    if (!fullName || fullName.length > 150) {
      this.errorMessage = 'Enter your full name (maximum 150 characters).';
      return;
    }
    if (!employeeId) {
      this.errorMessage = 'Enter your employee ID.';
      return;
    }
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email) || email.length > 256) {
      this.errorMessage = 'Enter a valid email address.';
      return;
    }
    if (this.isSavingDetails) return;

    this.isSavingDetails = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.profileService.updateDetails({ fullName, email }).subscribe({
      next: response => {
        if (this.profile) {
          this.profile.fullName = fullName;
          this.profile.employeeId = employeeId;
          this.profile.email = email;
        }
        this.detailsDraft = {
          fullName,
          employeeId: this.profile?.employeeId || this.detailsDraft.employeeId,
          email
        };
        this.isEditingDetails = false;
        this.isSavingDetails = false;
        this.successMessage = response?.message || 'Profile information updated successfully.';
        this.cdr.detectChanges();
      },
      error: error => {
        this.isSavingDetails = false;
        this.errorMessage = error?.error?.message || 'Unable to update your profile information.';
        this.cdr.detectChanges();
      }
    });
  }

  private isTheme(value: string): value is 'System' | 'Light' | 'Dark' {
    return value === 'System' || value === 'Light' || value === 'Dark';
  }

  private loadPhoto(): void {
    this.profileService.getPhoto().subscribe({
      next: blob => {
        this.releasePhotoUrl();

        this.photoUrl = URL.createObjectURL(blob);
      },

      error: error => {
        console.error('Profile photo loading failed:', error);

        this.releasePhotoUrl();
        this.photoUrl = null;
      }
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.successMessage = '';
    this.errorMessage = '';
    if (!file) return;
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      this.errorMessage = 'Choose a JPEG, PNG or WEBP image.';
      input.value = '';
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      this.errorMessage = 'The image must be 5 MB or smaller.';
      input.value = '';
      return;
    }
    this.selectedFile = file;
    this.releasePhotoUrl();
    this.photoUrl = URL.createObjectURL(file);
  }

  uploadPhoto(): void {
    if (!this.selectedFile || this.isUploading) return;

    const fileToUpload = this.selectedFile;

    this.isUploading = true;
    this.errorMessage = '';
    this.successMessage = '';

    this.profileService.uploadPhoto(fileToUpload).subscribe({
      next: response => {
        // Update upload state
        this.isUploading = false;

        // Clear selected file
        this.selectedFile = null;

        // Update profile state
        if (this.profile) {
          this.profile.hasProfilePhoto = true;
        }

        // Show success message immediately
        this.successMessage =
          response?.message || 'Profile photo uploaded successfully.';

        // Clear file input
        const input = document.getElementById(
          'profilePhoto'
        ) as HTMLInputElement | null;

        if (input) {
          input.value = '';
        }

        // Load the actual saved image from backend
        this.loadPhoto();

        this.cdr.detectChanges();
      },

      error: error => {
        this.isUploading = false;

        this.errorMessage =
          error?.error?.message ||
          'Unable to upload the profile photo.';

        this.cdr.detectChanges();

        console.error('Profile photo upload error:', error);
      }
    });
  }

  removePhoto(): void {
    if (!this.profile?.hasProfilePhoto) return;

    this.errorMessage = '';
    this.successMessage = '';

    this.profileService.deletePhoto().subscribe({
      next: response => {
        this.releasePhotoUrl();
        this.photoUrl = null;
        this.selectedFile = null;
        if (this.profile) {
          this.profile.hasProfilePhoto = false;
        }
        this.successMessage =
          response?.message || 'Profile photo removed successfully.';

        const input = document.getElementById(
          'profilePhoto'
        ) as HTMLInputElement | null;

        if (input) input.value = '';
      },

      error: error => {
        this.errorMessage =
          error?.error?.message ||
          'Unable to remove the profile photo.';
      }
    });
  }

  savePreferences(): void {
    if (this.isSaving) return;
    this.isSaving = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.profileService.updatePreferences({
      inAppNotifications: this.inAppNotifications,
      theme: this.selectedTheme
    }).subscribe({
      next: response => {
        this.successMessage = response.message;
        this.isSaving = false;
        this.applyTheme(this.selectedTheme);
      },
      error: error => {
        this.errorMessage = error?.error?.message || 'Unable to save your preferences.';
        this.isSaving = false;
      }
    });
  }

  goBack(): void {
    void this.router.navigate(['/qms']);
  }

  private applyTheme(theme: 'System' | 'Light' | 'Dark'): void {
    document.documentElement.dataset['qmsTheme'] = theme.toLowerCase();
  }

  private releasePhotoUrl(): void {
    if (this.photoUrl?.startsWith('blob:')) URL.revokeObjectURL(this.photoUrl);
    this.photoUrl = null;
  }
}
