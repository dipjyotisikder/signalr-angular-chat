using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using SignalR.Api.MessagingModule.Models;
using SignalR.Api.UserModule.Models;

namespace SignalR.UnitTests;

/// <summary>
/// Runs the hub and the API together, with real SignalR clients.
/// </summary>
public class ChatHubTests : IClassFixture<ChatApiFactory>
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Silence = TimeSpan.FromSeconds(1);

    private readonly ChatApiFactory _api;

    public ChatHubTests(ChatApiFactory api)
    {
        _api = api;
    }

    [Fact]
    public async Task Hub_refuses_a_visitor_who_is_not_signed_in()
    {
        var response = await _api.CreateClient().PostAsync("/signalR/applicationHub/negotiate?negotiateVersion=1", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Hub_accepts_the_token_from_the_query_string()
    {
        var token = await _api.SignInAsync(UniqueName("query"));

        var response = await _api.CreateClient()
            .PostAsync($"/signalR/applicationHub/negotiate?negotiateVersion=1&access_token={token}", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_new_message_reaches_every_member_who_joined_the_conversation()
    {
        var aliceToken = await _api.SignInAsync(UniqueName("alice"));
        var bobToken = await _api.SignInAsync(UniqueName("bob"));
        var conversationId = await _api.CreateConversationAsync(aliceToken, "Release plan");

        // Opening the conversation makes bob a member.
        (await _api.CreateClient(bobToken).GetAsync($"/messaging/conversations/{conversationId}/audiences"))
            .EnsureSuccessStatusCode();

        await using var bob = await _api.ConnectAsync(bobToken);
        var received = WaitFor<MessageModel>(bob, "MessageIsCreated");
        await bob.InvokeAsync("JoinConversation", conversationId);

        var response = await _api.CreateClient(aliceToken)
            .PostAsJsonAsync($"/messaging/conversations/{conversationId}/messages", new { text = "Ship it" });
        response.EnsureSuccessStatusCode();

        var message = await received.WaitAsync(Wait);
        Assert.Equal(conversationId, message.ConversationId);
        Assert.Equal("Ship it", message.Text);
    }

    [Fact]
    public async Task A_message_does_not_reach_a_page_that_has_another_conversation_open()
    {
        var aliceToken = await _api.SignInAsync(UniqueName("alice"));
        var firstConversation = await _api.CreateConversationAsync(aliceToken, "First");
        var secondConversation = await _api.CreateConversationAsync(aliceToken, "Second");

        await using var alice = await _api.ConnectAsync(aliceToken);
        var received = WaitFor<MessageModel>(alice, "MessageIsCreated");
        await alice.InvokeAsync("JoinConversation", secondConversation);

        (await _api.CreateClient(aliceToken)
            .PostAsJsonAsync($"/messaging/conversations/{firstConversation}/messages", new { text = "Hello" }))
            .EnsureSuccessStatusCode();

        Assert.False(await ArrivesWithin(received, Silence));
    }

    [Fact]
    public async Task Joining_a_conversation_without_being_a_member_is_refused()
    {
        var aliceToken = await _api.SignInAsync(UniqueName("alice"));
        var malloryToken = await _api.SignInAsync(UniqueName("mallory"));
        var conversationId = await _api.CreateConversationAsync(aliceToken, "Private");

        await using var mallory = await _api.ConnectAsync(malloryToken);

        var error = await Assert.ThrowsAsync<HubException>(
            () => mallory.InvokeAsync("JoinConversation", conversationId));
        Assert.Contains("You are not a member of this conversation.", error.Message);
    }

    [Fact]
    public async Task Posting_to_a_conversation_without_being_a_member_returns_403()
    {
        var aliceToken = await _api.SignInAsync(UniqueName("alice"));
        var malloryToken = await _api.SignInAsync(UniqueName("mallory"));
        var conversationId = await _api.CreateConversationAsync(aliceToken, "Private");

        var response = await _api.CreateClient(malloryToken)
            .PostAsJsonAsync($"/messaging/conversations/{conversationId}/messages", new { text = "Hi" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Typing_reaches_the_other_members_but_not_the_typist()
    {
        var aliceToken = await _api.SignInAsync(UniqueName("alice"));
        var bobToken = await _api.SignInAsync(UniqueName("bob"));
        var conversationId = await _api.CreateConversationAsync(aliceToken, "Standup");
        (await _api.CreateClient(bobToken).GetAsync($"/messaging/conversations/{conversationId}/audiences"))
            .EnsureSuccessStatusCode();

        await using var alice = await _api.ConnectAsync(aliceToken);
        await using var bob = await _api.ConnectAsync(bobToken);
        var aliceSees = WaitFor<UserModel>(alice, "UserIsTyping");
        var bobSees = WaitFor<UserModel>(bob, "UserIsTyping");
        await alice.InvokeAsync("JoinConversation", conversationId);
        await bob.InvokeAsync("JoinConversation", conversationId);

        await alice.InvokeAsync("SendTyping", conversationId, true);

        var typist = await bobSees.WaitAsync(Wait);
        Assert.True(typist.IsTyping);
        Assert.False(await ArrivesWithin(aliceSees, Silence));
    }

    [Fact]
    public async Task Messages_posted_at_the_same_time_all_get_their_own_id()
    {
        var aliceToken = await _api.SignInAsync(UniqueName("alice"));
        var conversationId = await _api.CreateConversationAsync(aliceToken, "Busy");
        var client = _api.CreateClient(aliceToken);

        var responses = await Task.WhenAll(Enumerable.Range(1, 20).Select(i =>
            client.PostAsJsonAsync($"/messaging/conversations/{conversationId}/messages", new { text = $"Message {i}" })));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var messages = await Task.WhenAll(responses.Select(r => r.Content.ReadFromJsonAsync<MessageModel>()));
        Assert.Equal(20, messages.Select(m => m!.Id).Distinct().Count());
    }

    private static string UniqueName(string name) => $"{name}-{Guid.NewGuid():N}";

    private static Task<T> WaitFor<T>(HubConnection connection, string method)
    {
        var received = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<T>(method, value => received.TrySetResult(value));
        return received.Task;
    }

    private static async Task<bool> ArrivesWithin<T>(Task<T> task, TimeSpan time)
    {
        return await Task.WhenAny(task, Task.Delay(time)) == task;
    }
}
