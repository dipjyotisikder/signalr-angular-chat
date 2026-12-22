import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { CommonModule } from '@angular/common';
import { HTTP_INTERCEPTORS, provideHttpClient, withInterceptorsFromDi } from '@angular/common/http';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AppComponent } from './app.component';
import { AppRoutes } from './app.routes';
import { SharedModule } from './shared/shared.module';
import { SelfHostedComponent } from './selfhosted/selfhosted.component';
import { MessageBoxComponent } from './selfhosted/message-box/message-box.component';
import { RegisterUserComponent } from './selfhosted/register-user/register-user.component';
import { MessageConversationComponent } from './selfhosted/message-conversation/message-conversation.component';
import { TokenInterceptor } from './shared/token.interceptor';
import { TimeAgoPipe } from './shared/timeAgo.pipe';

@NgModule({
  imports: [
    CommonModule,
    BrowserModule,
    AppRoutes,
    SharedModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
  ],

  declarations: [
    AppComponent,
    SelfHostedComponent,
    MessageBoxComponent,
    RegisterUserComponent,
    MessageConversationComponent,
  ],

  providers: [
    provideHttpClient(withInterceptorsFromDi()),
    {
      provide: HTTP_INTERCEPTORS,
      useClass: TokenInterceptor,
      multi: true,
    },
    TimeAgoPipe,
  ],
  bootstrap: [AppComponent],
})
export class AppModule {}
