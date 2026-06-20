using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using RealTimeChatApp.Models;
using System.Collections.Concurrent;

namespace RealTimeChatApp.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;

        private static readonly ConcurrentDictionary<string, string> OnlineUsers = new();

        public ChatHub(ApplicationDbContext context)
        {
            _context = context;
        }

        public override async Task OnConnectedAsync()
        {
            var username = Context.User?.Identity?.Name;

            if (!string.IsNullOrEmpty(username))
            {
                OnlineUsers[username] = Context.ConnectionId;

                await Clients.All.SendAsync("OnlineUsers", OnlineUsers.Keys.ToList());
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var username = Context.User?.Identity?.Name;

            if (!string.IsNullOrEmpty(username))
            {
                OnlineUsers.TryRemove(username, out _);

                await Clients.All.SendAsync("OnlineUsers", OnlineUsers.Keys.ToList());
            }

            await base.OnDisconnectedAsync(exception);
        }

        
        public async Task SendMessage(string sender, string receiver, string message)
        {
            var chat = new ChatMessage
            {
                SenderId = sender,
                ReceiverId = receiver,
                Message = message,
                SentAt = DateTime.Now,
                Type = MessageType.Private   
            };

            _context.ChatMessages.Add(chat);
            await _context.SaveChangesAsync();

            if (OnlineUsers.TryGetValue(receiver, out string? receiverConnectionId))
            {
                await Clients.Client(receiverConnectionId)
                    .SendAsync("ReceiveMessage",
                        sender, receiver, message,
                        chat.SentAt.ToString("dd-MM-yyyy HH:mm:ss"));
            }

            await Clients.Caller
                .SendAsync("ReceiveMessage",
                    sender, receiver, message,
                    chat.SentAt.ToString("dd-MM-yyyy HH:mm:ss"));
        }

       
        public async Task JoinGroup(string groupName)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

            await Clients.Caller.SendAsync("GroupJoined", groupName);
        }

       
        public async Task SendGroupMessage(string groupName, string sender, string message)
        {
            var chat = new ChatMessage
            {
                SenderId = sender,
                ReceiverId = null,
                GroupId = 0,
                Type = MessageType.Group,
                Message = message,
                SentAt = DateTime.Now
            };

            _context.ChatMessages.Add(chat);
            await _context.SaveChangesAsync();

            await Clients.Group(groupName)
                .SendAsync("ReceiveGroupMessage",
                    sender, groupName, message,
                    chat.SentAt.ToString("dd-MM-yyyy HH:mm:ss"));
        }

       
        public async Task CreateGroup(string groupName)
        {
            var exists = await _context.ChatGroups
                .AnyAsync(x => x.GroupName == groupName);

            if (exists) return;

            var group = new ChatGroup
            {
                GroupName = groupName,
                CreatedDate = DateTime.Now
            };

            _context.ChatGroups.Add(group);
            await _context.SaveChangesAsync();

            await Clients.Caller.SendAsync("GroupCreated", group);
        }

       
        public async Task LoadPrivateMessages(string user1, string user2, int skip = 0)
        {

            Console.WriteLine("🔥 LoadPrivateMessages CALLED");

            var message = await _context.ChatMessages.ToListAsync();

            Console.WriteLine("TOTAL MESSAGES: " + message.Count);

            await Clients.Caller.SendAsync("LoadPrivateMessages", message);
            var messages = await _context.ChatMessages
                .Where(x =>
                    x.Type == MessageType.Private &&   
                    (
                        (x.SenderId == user1 ) ||
                        (x.SenderId == user2)
                    )
                )
                .OrderByDescending(x => x.SentAt)
                .Skip(skip)
                .Take(20)
                .OrderBy(x => x.SentAt)
                .ToListAsync();

            await Clients.Caller.SendAsync("LoadPrivateMessages", messages);
        }

        
        public async Task LoadGroupMessages(int groupId, int skip = 0)
        {
            var messages = await _context.ChatMessages
                .Where(x =>
                    x.Type == MessageType.Group &&
                    x.GroupId == groupId)
                .OrderByDescending(x => x.SentAt)
                .Skip(skip)
                .Take(20)
                .OrderBy(x => x.SentAt)
                .ToListAsync();

            await Clients.Caller.SendAsync("LoadGroupMessages", messages);
        }

        
    }
}