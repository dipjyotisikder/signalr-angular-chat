export const HubConstants = {
  HUB_ENDPOINT: '/signalR/applicationHub',

  // Methods the server calls on this page. They match IChatClient on the server.
  serverEvents: {
    MESSAGE_IS_CREATED: 'MessageIsCreated',
    USER_IS_JOINED: 'UserIsJoined',
    USER_IS_TYPING: 'UserIsTyping',
  },

  // Methods this page calls on the hub. They match ApplicationHub on the server.
  hubMethods: {
    JOIN_CONVERSATION: 'JoinConversation',
    LEAVE_CONVERSATION: 'LeaveConversation',
    SEND_TYPING: 'SendTyping',
  },
};
