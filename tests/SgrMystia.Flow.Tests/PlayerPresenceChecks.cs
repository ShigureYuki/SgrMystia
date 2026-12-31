using SgrMystia;
using SgrMystia.Network;
using SgrMystia.UI;

static class PlayerPresenceChecks
{
    public static void Run(Action<bool, string> check)
    {
        var self = new Player { Uid = 1, Name = "self", Membership = 10 };
        var peer = new Player { Uid = 2, Name = "peer", Membership = 20 };
        var stranger = new Player { Uid = 3, Name = "stranger", Membership = 30 };
        var room = new Room { Id = 0xABCD, Host = 1, Members = [self, peer] };
        var state = new Snapshot { Room = room };
        void Change(Snapshot before, Snapshot after)
        {
            InGameConsole.Messages.Clear();
            PlayerPresenceNotice.ShowChanges(before, after, self.Uid);
        }
        bool Messages(params string[] expected) => InGameConsole.Messages.SequenceEqual(expected);

        Change(new(), state);
        check(Messages(), "首次同步不把已有在线玩家或房间成员报为新加入");
        Change(state, state.Copy());
        check(Messages(), "重复快照不产生进出提示");
        Change(state, state with { Room = room with { Members = [self, peer with { Name = "rename" }] } });
        check(Messages(), "改名不产生进出提示");
        var joined = state with { Room = room with { Members = [self, peer, stranger] } };
        Change(state, joined);
        check(Messages("PeerJoined: stranger"), "新玩家只显示一次加入");
        Change(joined, state);
        check(Messages("PeerLeft: stranger"), "掉线只显示一次离开");
        Change(state, state with { Room = room with { Members = [self, peer with { Membership = 21 }] } });
        check(Messages("PeerLeft: peer", "PeerJoined: peer"), "相同 UID 重新入房按入房代号识别离开与加入");
        var named = state with { Room = room with { Members = [self, peer, stranger with { Name = "<b>name</b>" }] } };
        Change(state, named);
        check(Messages("PeerJoined: ＜b＞name＜/b＞"), "玩家名字不能注入控制台富文本");
        LiveModeManager.IsActive = true;
        Change(state, named);
        check(Messages("PeerJoined: UID-3"), "直播模式提示使用 UID 不暴露玩家名字");
        LiveModeManager.IsActive = false;
        Snapshot Content(string version) => new() { Room = room with { Members = [
            self with { Resources = new() { PackIds = ["a@1", "b@2"] } },
            peer with { Resources = new() { PackIds = ["b@2", version] } }
        ] } };
        Change(new(), Content("a@1"));
        check(Messages(), "内容加载顺序不同不误报");
        Change(new(), Content("a@2"));
        check(Messages("ContentMismatch: peer"), "首次入房检查自定义内容版本");
        Change(Content("a@2"), Content("a@2"));
        check(Messages(), "同一成员只提示一次");
    }
}
