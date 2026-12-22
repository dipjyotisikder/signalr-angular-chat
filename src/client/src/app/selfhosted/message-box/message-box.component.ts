import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnDestroy,
  OnInit,
  ViewChild,
} from '@angular/core';
import { SelfHostedService } from '../selfhosted.services';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  Validators,
} from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { MessageModel } from '../../models/MessageModel';
import { ConversationAudienceModel } from '../../models/ConversationModel';
import { ConnectionStatus, HubService } from '../../shared/hub.services';
import { AuthService } from '../../shared/auth.service';
import { TimeAgoPipe } from '../../shared/timeAgo.pipe';
import { UserModel } from '../../models/UserModel';
import { Subscription } from 'rxjs';

// Send "typing" at most this often, and clear it after this long without a key press.
const TYPING_SEND_INTERVAL_MS = 2000;
const TYPING_IDLE_MS = 3000;

@Component({
  selector: 'app-message-box',
  templateUrl: './message-box.component.html',
  styleUrls: ['./message-box.component.css'],
  changeDetection: ChangeDetectionStrategy.Eager,
  standalone: false,
})
export class MessageBoxComponent implements OnInit, OnDestroy {
  currentUserId: number;

  conversationId: number | null = null;
  conversationAudience: ConversationAudienceModel | null = null;

  messageList: MessageModel[] = [];
  messageListLoaded: boolean = false;

  messageForm: FormGroup;

  connectionStatus: ConnectionStatus = 'offline';
  errorText = '';

  typingUsers: UserModel[] = [];
  private typingUsersTimeout: any = null;
  private typingLastSentAt = 0;
  private typingIdleTimeout: any = null;

  private subscriptions: Subscription = new Subscription();

  @ViewChild('chatBody') private chatBody?: ElementRef<HTMLElement>;

  constructor(
    private formBuilder: FormBuilder,
    private route: ActivatedRoute,
    private timeAgoPipe: TimeAgoPipe,
    private service: SelfHostedService,
    private hubService: HubService,
    authService: AuthService
  ) {
    this.currentUserId = authService.currentUserId();

    this.messageForm = this.formBuilder.group({
      text: new FormControl('', Validators.required),
    });
  }

  ngOnInit() {
    // Listen before joining, so no update is missed.
    this.subscriptions.add(
      this.hubService.messageIsCreated$.subscribe((message) => {
        if (message.conversationId !== this.conversationId) return;
        this.addMessages([message]);
        message.creatorUser && this.removeTyping(message.creatorUser);
      })
    );

    this.subscriptions.add(
      this.hubService.userIsJoined$.subscribe((user) => {
        if (
          this.conversationAudience &&
          !this.conversationAudience.audienceUsers.some((x) => x.id == user.id)
        ) {
          this.conversationAudience.audienceUsers.push(user);
        }
      })
    );

    this.subscriptions.add(
      this.hubService.userIsTyping$.subscribe((user) => {
        if (user.isTyping) {
          this.activateTyping(user);
        } else {
          this.removeTyping(user);
        }
      })
    );

    // After a reconnect, read the messages and members again, because pushes sent while offline are lost.
    this.subscriptions.add(
      this.hubService.reconnected$.subscribe(() => this.catchUp())
    );

    this.subscriptions.add(
      this.hubService.status$.subscribe((status) => (this.connectionStatus = status))
    );

    this.subscriptions.add(
      this.route.params.subscribe((routeData) => this.openConversation(+routeData['id']))
    );
  }

  get connectionText(): string {
    switch (this.connectionStatus) {
      case 'live':
        return 'Live';
      case 'connecting':
        return 'Connecting...';
      case 'reconnecting':
        return 'Connection lost. Reconnecting...';
      default:
        return 'Offline. Trying to connect...';
    }
  }

  get typingText(): string {
    const names = this.typingUsers.map((user) => user.fullName ?? 'Someone');
    if (names.length === 1) return `${names[0]} is typing`;
    return `${names.slice(0, -1).join(', ')} and ${names[names.length - 1]} are typing`;
  }

  onSubmit() {
    const text = (this.messageForm.value.text ?? '').trim();
    if (!text || this.conversationId === null) {
      this.messageForm.controls['text'].markAsTouched();
      return;
    }

    this.service
      .createMessage({ conversationId: this.conversationId, text })
      .subscribe({
        next: (message) => {
          // The push may arrive first. addMessages ignores the copy.
          this.addMessages([message]);
          this.messageForm.reset({ text: '' });
          this.stopTyping();
        },
        error: () => (this.errorText = 'The message was not sent. Try again.'),
      });
  }

  onTyping() {
    if (this.conversationId === null) return;

    const now = Date.now();
    if (now - this.typingLastSentAt > TYPING_SEND_INTERVAL_MS) {
      this.typingLastSentAt = now;
      this.hubService.sendTyping(this.conversationId, true);
    }

    this.typingIdleTimeout && clearTimeout(this.typingIdleTimeout);
    this.typingIdleTimeout = setTimeout(() => this.stopTyping(), TYPING_IDLE_MS);
  }

  onBlur() {
    this.stopTyping();
  }

  ngOnDestroy() {
    this.leaveConversation();
    this.subscriptions.unsubscribe();
    this.typingUsersTimeout && clearTimeout(this.typingUsersTimeout);
    this.typingIdleTimeout && clearTimeout(this.typingIdleTimeout);
  }

  timeTransform(date: any): string {
    return this.timeAgoPipe.transform(date);
  }

  private openConversation(conversationId: number) {
    this.leaveConversation();

    this.conversationId = conversationId;
    this.conversationAudience = null;
    this.messageList = [];
    this.messageListLoaded = false;
    this.errorText = '';

    // This call makes the user a member, so it goes first.
    this.service.getConversationAudiences(conversationId).subscribe({
      next: (audience) => {
        this.conversationAudience = audience;
        this.loadMessages();

        // Load again after joining, to catch messages and members added meanwhile.
        this.hubService
          .joinConversation(conversationId)
          .then(() => this.catchUp())
          .catch((error) => (this.errorText = this.hubErrorText(error)));
      },
      error: () => (this.errorText = 'This conversation could not be opened.'),
    });
  }

  private leaveConversation() {
    if (this.conversationId !== null) {
      this.stopTyping();
      this.hubService.leaveConversation(this.conversationId);
    }
  }

  private catchUp() {
    this.loadMessages();
    this.loadMembers();
  }

  private loadMembers() {
    const conversationId = this.conversationId;
    if (conversationId === null) return;

    this.service.getConversationAudiences(conversationId).subscribe((audience) => {
      if (conversationId !== this.conversationId || !this.conversationAudience) return;
      for (const user of audience.audienceUsers) {
        if (!this.conversationAudience.audienceUsers.some((x) => x.id == user.id)) {
          this.conversationAudience.audienceUsers.push(user);
        }
      }
    });
  }

  private loadMessages() {
    const conversationId = this.conversationId;
    if (conversationId === null) return;

    this.service.getMessages(conversationId).subscribe((messages) => {
      if (conversationId !== this.conversationId) return;
      this.addMessages(messages);
      this.messageListLoaded = true;
    });
  }

  // Adds messages once each, in the order they were posted.
  private addMessages(messages: MessageModel[]) {
    const newMessages = messages.filter(
      (message) => !this.messageList.some((x) => x.id === message.id)
    );
    if (newMessages.length) {
      this.messageList = [...this.messageList, ...newMessages].sort((a, b) => a.id - b.id);
      this.scrollToBottom();
    }
  }

  // Wait for the view to render the new messages, then show the latest one.
  private scrollToBottom() {
    setTimeout(() => {
      const body = this.chatBody?.nativeElement;
      if (body) body.scrollTop = body.scrollHeight;
    });
  }

  private stopTyping() {
    this.typingIdleTimeout && clearTimeout(this.typingIdleTimeout);
    if (this.typingLastSentAt && this.conversationId !== null) {
      this.typingLastSentAt = 0;
      this.hubService.sendTyping(this.conversationId, false);
    }
  }

  private activateTyping(user: UserModel) {
    if (!this.typingUsers.some((x) => x.id == user.id)) {
      this.typingUsers.push(user);
      this.scrollToBottom();
    }

    // Clear the bubble if the "stopped typing" message never arrives.
    this.typingUsersTimeout && clearTimeout(this.typingUsersTimeout);
    this.typingUsersTimeout = setTimeout(() => {
      this.typingUsers = [];
    }, TYPING_IDLE_MS + TYPING_SEND_INTERVAL_MS);
  }

  private removeTyping(user: UserModel) {
    this.typingUsers = this.typingUsers.filter((x) => x.id != user.id);
  }

  private hubErrorText(error: any): string {
    // Show only the hub's own message, without the client's prefix.
    const message: string = error?.message ?? '';
    return message.replace(/^.*HubException: /, '') || 'Could not join the conversation.';
  }
}
