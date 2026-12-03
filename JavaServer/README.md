# MulRPGDemo Java 联机服务端

`JavaServer/` 位于 MulRPGDemo 仓库内，是项目唯一的联机服务端。`ArenaServer.java` 是现有服务进程的入口。后续房间、角色动作、战斗、敌人、任务和存档的联机实现都接入同一服务端。Unity 客户端通过现有 Java 房间连接发送玩家意图，由 Java 校验、推进游戏状态并广播结果，客户端负责输入、镜头、界面和动画表现。单人模式由 Unity 本地运行。

安装 JDK 21 后，双击项目根目录的 `Start-JavaServer.bat`。CMD 窗口会启动 Java 服务端，默认监听 `127.0.0.1:7777`。启动时显示本次日志文件的路径，实时输出同时写入 `Logs/JavaServer/`。

在同一个 CMD 窗口输入命令并按回车。

| 命令 | 用途 |
| --- | --- |
| `help` | 显示命令列表 |
| `status` | 查看在线人数、当前 Tick、木桩血量、移速倍率和攻击日志开关 |
| `players` | 查看在线玩家 ID |
| `movespeed` | 查看当前移速倍率 |
| `movespeed 1.5` | 立即将房间移速设为原来的 1.5 倍，已在房间里的玩家也会生效 |
| `trace on` / `trace off` | 开关攻击日志，包含起手、缓存、命中和挥空等结果 |
| `kick 3` | 断开 ID 为 3 的玩家 |
| `log` | 显示本次日志的完整路径 |
| `stop` | 停服并断开客户端 |

服务端启动时读取 `JavaServer/server.properties` 中的 `move-speed-scale`。默认是 `1.25`，允许 `0.1` 到 `3.0`。`1.0` 对应原来的满输入跑速约 2.56 米/秒。CMD 中的调整在本次运行期间有效，需要在重启后沿用时，把数值填到配置文件里。倍率作用于普通移动的根位移，跑步动画按 0.8 倍播放。

在 Unity 的 Game 场景进入 Play Mode，选择 **Join Local Java**。两个客户端连到同一地址即可在训练场互相看见。WASD 移动，左键挥大剑，Esc 离开房间。左上角显示木桩血量和服务器返回的攻击结果。

局域网测试时，在 CMD 的项目根目录运行 `Start-JavaServer.bat 0.0.0.0 7777`。Unity 编辑器在场景 GameManager 的 Client Address 和 Network Port 填入服务端地址与端口，然后选择 **Join Java Server**。游戏构建也可用 `-java-host 192.168.1.10 -java-port 7777` 指定连接地址。

需要无交互启动时，可以直接运行 `java JavaServer/ArenaServer.java`。

房间使用 JDK 自带的 TCP，单房间最多 8 人。Java 每秒模拟 50 Tick，每两 Tick 下发一次快照。移动和攻击使用独立序号。服务端基于收到请求的 Tick 判断连招窗口，发送排队、起手和命中结果。当前覆盖平面移动、大剑四段、木桩命中和重生。跳跃、翻滚、完整矿区、其他武器、任务与存档的联机功能待接入。
