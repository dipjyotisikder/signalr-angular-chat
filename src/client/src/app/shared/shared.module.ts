import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { NavigationComponent } from './navigation/navigation.component';
import { AvatarComponent } from './avatar/avatar.component';

@NgModule({
  imports: [CommonModule, RouterModule],

  declarations: [NavigationComponent, AvatarComponent],

  exports: [NavigationComponent, AvatarComponent],
})
export class SharedModule {}
