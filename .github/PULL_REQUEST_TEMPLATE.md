## What and why

<!-- One topic per pull request. What changes, and what problem it solves. -->

## Checklist

- [ ] `dotnet build SignalR.slnx -c Release -warnaserror` passes
- [ ] `dotnet test SignalR.slnx` passes, with a test for any change to the hub or to who receives what
- [ ] `npm run build:client` passes
- [ ] Checked with `docker compose up --build`, in two browsers
- [ ] Changelog updated under **Unreleased**
