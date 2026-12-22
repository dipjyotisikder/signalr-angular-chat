import { Component, OnInit, ChangeDetectionStrategy } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  FormControl,
  FormGroup,
  Validators,
} from '@angular/forms';
import { SelfHostedService } from '../selfhosted.services';
import { UserModel } from '../../models/UserModel';
import { Router } from '@angular/router';
import { AuthService } from '../../shared/auth.service';

@Component({
  selector: 'app-register-user',
  templateUrl: './register-user.component.html',
  styleUrl: './register-user.component.css',
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false,
})
export class RegisterUserComponent implements OnInit {
  userForm: FormGroup;

  constructor(
    private formBuilder: FormBuilder,
    private router: Router,
    private selfHostedService: SelfHostedService,
    private authService: AuthService
  ) {
    this.userForm = this.formBuilder.group({
      fullName: new FormControl('', Validators.required),
      photoUrl: new FormControl(''),
    });
  }

  onSubmit() {
    if (!this.userForm.valid) {
      this.userForm.markAllAsTouched();
      return;
    }

    this.selfHostedService
      .createUser(this.userForm.value)
      .subscribe((success) => {
        this.userForm.reset();
        this.authService.setToken(success.accessToken, success.refreshToken);

        this.router.navigate(['/selfhosted/messaging']);
      });
  }

  ngOnInit(): void {}
}
