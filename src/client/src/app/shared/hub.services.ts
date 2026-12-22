import { Injectable } from '@angular/core';
import * as signalR from '@microsoft/signalr';
import { BehaviorSubject, Subject } from 'rxjs';
import { HubConstants } from '../Constants';
import { MessageModel } from '../models/MessageModel';
import { UserModel } from '../models/UserModel';
import { AuthService } from './auth.service';
import { ConfigService } from './config.service';

export type ConnectionStatus = 'connecting' | 'live' | 'reconnecting' | 'offline';

const RETRY_DELAY_MS = 5000;

@Injectable({
  providedIn: 'root',
})
export class HubService {
  private connection: signalR.HubConnection | null = null;
  private starting: Promise<void> | null = null;
  private conversationId: number | null = null;

  private messageIsCreated = new Subject<MessageModel>();
  private userIsJoined = new Subject<UserModel>();
  private userIsTyping = new Subject<UserModel>();
  private reconnected = new Subject<void>();
  private status = new BehaviorSubject<ConnectionStatus>('offline');

  readonly messageIsCreated$ = this.messageIsCreated.asObservable();
  readonly userIsJoined$ = this.userIsJoined.asObservable();
  readonly userIsTyping$ = this.userIsTyping.asObservable();
  readonly reconnected$ = this.reconnected.asObservable();
  readonly status$ = this.status.asObservable();

  constructor(
    private authService: AuthService,
    private configService: ConfigService
  ) {}

  /**
   * Connects if needed, then joins the conversation's group, so its updates reach this page.
   */
  async joinConversation(conversationId: number): Promise<void> {
    this.conversationId = conversationId;

    const connection = this.getConnection();
    if (connection.state === signalR.HubConnectionState.Disconnected) {
      // Starting joins the current conversation once the connection is up.
      await this.start(connection);
      return;
    }

    if (connection.state === signalR.HubConnectionState.Connected) {
      await connection.invoke(HubConstants.hubMethods.JOIN_CONVERSATION, conversationId);
    }

    // Otherwise the connection is starting or reconnecting, and joins when it is back.
  }

  async leaveConversation(conversationId: number): Promise<void> {
    if (this.conversationId === conversationId) {
      this.conversationId = null;
    }

    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      await this.connection
        .invoke(HubConstants.hubMethods.LEAVE_CONVERSATION, conversationId)
        .catch(() => undefined);
    }
  }

  sendTyping(conversationId: number, isTyping: boolean): void {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      this.connection
        .invoke(HubConstants.hubMethods.SEND_TYPING, conversationId, isTyping)
        .catch(() => undefined);
    }
  }

  async stop(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    this.conversationId = null;
    await connection?.stop();
  }

  private getConnection(): signalR.HubConnection {
    if (this.connection) {
      return this.connection;
    }

    const config = this.configService.getConfig();
    const connection = new signalR.HubConnectionBuilder()
      .withUrl(config?.signalrUrl ?? HubConstants.HUB_ENDPOINT, {
        // Runs before each connect, so the token stays fresh.
        accessTokenFactory: () => this.authService.getValidAccessToken(),
      })
      .withAutomaticReconnect()
      .build();

    // Register handlers before start(), so no message is missed.
    connection.on(HubConstants.serverEvents.MESSAGE_IS_CREATED, (message: MessageModel) =>
      this.messageIsCreated.next(message)
    );
    connection.on(HubConstants.serverEvents.USER_IS_JOINED, (user: UserModel) =>
      this.userIsJoined.next(user)
    );
    connection.on(HubConstants.serverEvents.USER_IS_TYPING, (user: UserModel) =>
      this.userIsTyping.next(user)
    );

    connection.onreconnecting(() => this.status.next('reconnecting'));

    connection.onreconnected(async () => {
      // A new connection is in no group yet.
      await this.joinCurrentConversation(connection);
      this.status.next('live');

      // Reload messages sent while offline.
      this.reconnected.next();
    });

    connection.onclose(() => {
      this.status.next('offline');

      // Reconnect gave up. Keep trying while a chat is open.
      if (connection === this.connection && this.conversationId !== null) {
        setTimeout(() => this.restart(connection), RETRY_DELAY_MS);
      }
    });

    this.connection = connection;
    return connection;
  }

  private start(connection: signalR.HubConnection): Promise<void> {
    // Share one start between callers, so two pages never start the same connection twice.
    if (!this.starting) {
      this.starting = this.startWithRetry(connection).finally(() => (this.starting = null));
    }

    return this.starting;
  }

  private async startWithRetry(connection: signalR.HubConnection): Promise<void> {
    while (connection === this.connection) {
      try {
        this.status.next('connecting');
        await connection.start();
        await this.joinCurrentConversation(connection);
        this.status.next('live');
        return;
      } catch (error) {
        if (connection.state === signalR.HubConnectionState.Connected) {
          // The hub refused the join. Let the page show why.
          this.status.next('live');
          throw error;
        }

        // Automatic reconnect skips the first start, so retry here.
        this.status.next('offline');
        await new Promise((resolve) => setTimeout(resolve, RETRY_DELAY_MS));
      }
    }
  }

  private async restart(connection: signalR.HubConnection): Promise<void> {
    if (connection === this.connection && connection.state === signalR.HubConnectionState.Disconnected) {
      await this.start(connection).catch(() => undefined);
      this.reconnected.next();
    }
  }

  private async joinCurrentConversation(connection: signalR.HubConnection): Promise<void> {
    if (this.conversationId !== null) {
      await connection.invoke(HubConstants.hubMethods.JOIN_CONVERSATION, this.conversationId);
    }
  }
}
