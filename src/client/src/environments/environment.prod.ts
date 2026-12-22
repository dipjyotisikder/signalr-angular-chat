export const environment = {
  production: true,
  // In Docker, nginx serves the app and proxies the API and the hub,
  // so every call goes to the page's own address.
  apiBaseUrl: '',
  signalrHubEndpoint: '/signalR/applicationHub',
  signalrUrl: '/signalR/applicationHub',
};
