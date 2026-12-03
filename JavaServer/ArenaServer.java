import java.io.BufferedInputStream;
import java.io.BufferedReader;
import java.io.BufferedWriter;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.OutputStreamWriter;
import java.io.PrintWriter;
import java.net.InetSocketAddress;
import java.net.ServerSocket;
import java.net.Socket;
import java.net.SocketException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.NoSuchFileException;
import java.nio.file.Path;
import java.nio.file.StandardOpenOption;
import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;
import java.util.LinkedHashMap;
import java.util.Locale;
import java.util.Map;
import java.util.Properties;
import java.util.concurrent.ArrayBlockingQueue;
import java.util.concurrent.ExecutionException;
import java.util.concurrent.Executors;
import java.util.concurrent.ScheduledExecutorService;
import java.util.concurrent.Semaphore;
import java.util.concurrent.TimeUnit;

public final class ArenaServer {
    private static final int MAX_PLAYERS = 8;
    private static final int TICK_RATE = 50;
    private static final int DUMMY_MAX_HP = 100;
    private static final int BUFFER_TICKS = 13;
    private static final int INPUT_TIMEOUT_TICKS = 15;
    private static final double ARENA_HALF_WIDTH = 8;
    private static final double PLAYBACK_SPEED = 1.05;
    private static final double RUN_PLAYBACK_SCALE = 0.8;
    private static final double DEFAULT_MOVE_SPEED_SCALE = 1.25;
    private static final double MIN_MOVE_SPEED_SCALE = 0.1;
    private static final double MAX_MOVE_SPEED_SCALE = 3;
    private static final String MOVE_SPEED_PROPERTY = "move-speed-scale";
    private static final Path CONFIG_PATH = Path.of("JavaServer", "server.properties");
    private static final double DUMMY_CLEARANCE = 0.8;
    private static final double ATTACK_RANGE = 2.5;
    private static final double MIN_FACING_DOT = 0.2;
    private static final int[] SWING_TICKS = {51, 51, 48, 63};
    private static final int[] DAMAGE = {24, 26, 29, 31};
    // Idle_To_Run_ver_A_Root, local X/Z deltas sampled at 50 Hz with the great sword Avatar scale.
    private static final double[] START_ROOT_DELTAS = {
        0.005097, -0.005004, 0.004985, -0.000105, 0.004581, 0.007330,
        0.003936, 0.022773, 0.003394, 0.034902, 0.003064, 0.039728,
        0.002943, 0.045627, 0.003032, 0.051175, 0.003314, 0.065206,
        0.003537, 0.076369, 0.003517, 0.085125, 0.003252, 0.077440,
        0.002740, 0.062434, 0.001990, 0.036169, 0.001282, 0.012390,
        0.000888, -0.000386, 0.000807, -0.002578, 0.000823, -0.001901,
        0.000274, -0.000633
    };
    // Run_Fast_to_Idle_ver_A_Root, local X/Z deltas sampled at 50 Hz with the great sword Avatar scale.
    private static final double[] STOP_ROOT_DELTAS = {
        0.004892, 0.124999, 0.004912, 0.125533, 0.004951, 0.126600,
        0.004515, 0.114439, 0.003977, 0.100067, 0.003159, 0.079860,
        0.002555, 0.064268, 0.002206, 0.053480, 0.002114, 0.047498,
        0.002278, 0.046319, 0.002531, 0.046502, 0.002658, 0.045039,
        0.002721, 0.043867, 0.002720, 0.042988, 0.002655, 0.042401,
        0.002526, 0.042105, 0.002333, 0.042102, 0.002104, 0.042391,
        0.001907, 0.042971, 0.001749, 0.043844, 0.001631, 0.045009,
        0.001552, 0.046466, 0.001513, 0.048214, 0.001537, 0.049935,
        0.001509, 0.050088, 0.001169, 0.048717, 0.000504, 0.045869,
        -0.000485, 0.041544, -0.001810, 0.035742, -0.003181, 0.028463,
        -0.004212, 0.022268, -0.004885, 0.018473, -0.005203, 0.015174,
        -0.005220, 0.012373, -0.005383, 0.010067, -0.005789, 0.008259,
        -0.005916, 0.006947, -0.005943, 0.006132, -0.006033, 0.005813,
        -0.006154, 0.005991, -0.006319, 0.006666, -0.006333, 0.007733,
        -0.006086, 0.007813, -0.005616, 0.007542, -0.005154, 0.007299,
        -0.004758, 0.007086, -0.004425, 0.006900, -0.004155, 0.006744,
        -0.003947, 0.006616, -0.003802, 0.006517, -0.003720, 0.006447,
        -0.003700, 0.006406, -0.003743, 0.006393, -0.003845, 0.006409,
        -0.003904, 0.006453
    };
    // Run_ver_A_Root, local X/Z deltas sampled at 37 equal intervals over the full loop.
    private static final double[] RUN_ROOT_DELTAS = {
        0.002808, 0.063919, 0.002804, 0.063919, 0.002780, 0.063919,
        0.002865, 0.063919, 0.003091, 0.063919, 0.003463, 0.063919,
        0.003752, 0.063919, 0.003819, 0.063919, 0.003725, 0.063919,
        0.003480, 0.063918, 0.003135, 0.063919, 0.001646, 0.063919,
        -0.000943, 0.063919, -0.001560, 0.063918, -0.001102, 0.063919,
        0.005393, 0.063918, 0.005914, 0.063919, 0.001448, 0.063918,
        0.000648, 0.063918, 0.000283, 0.063918, 0.000690, 0.063918,
        0.000725, 0.063919, 0.000201, 0.063918, -0.000838, 0.063918,
        -0.001914, 0.063919, -0.002810, 0.063919, -0.003543, 0.063918,
        -0.004113, 0.063918, -0.004531, 0.063919, -0.004848, 0.063918,
        -0.004936, 0.063919, -0.004770, 0.063918, -0.004571, 0.063918,
        -0.003907, 0.063919, -0.003071, 0.063918, -0.002722, 0.063919,
        -0.002489, 0.063919
    };
    // Attack_4Combo_1A through Attack_4Combo_4, sampled on the attack playback clock.
    private static final double[][] ATTACK_ROOT_DELTAS = {
        {
            -0.021038, -0.009190, -0.020325, -0.017617, -0.019311, -0.029608,
            -0.013113, -0.016474, -0.009944, -0.004436, -0.004000, 0.025195,
            -0.001615, 0.041350, 0.000109, 0.053814, 0.006675, 0.109783,
            0.012515, 0.148951, 0.018939, 0.192035, 0.026258, 0.217832,
            0.022167, 0.217765, 0.010574, 0.210141, -0.018323, 0.195816,
            -0.025413, 0.169486, 0.005305, 0.027858, 0.006021, 0.025187,
            0.006632, 0.022910, 0.003405, 0.019364, 0.002797, 0.018263,
            0.002020, 0.016657, 0.002588, 0.015617, 0.004826, 0.015292,
            0.013646, 0.015176, 0.011982, 0.015810, 0.010772, 0.016262,
            0.003619, 0.018469, 0.000006, 0.019441, -0.004810, 0.020737,
            -0.006642, 0.039662, -0.008804, 0.046028, -0.014141, 0.054241,
            -0.015516, 0.055270, -0.015792, 0.055155, -0.011030, 0.047862,
            -0.008841, 0.042919, -0.006582, 0.037816, -0.001280, 0.032721,
            -0.000170, 0.030506, 0.001017, 0.026896, 0.000731, 0.023283,
            0.000440, 0.021291, -0.000671, 0.017344, -0.000424, 0.014975,
            -0.000226, 0.013081, -0.001005, 0.009285, -0.001045, 0.007797,
            -0.001068, 0.005582, -0.001092, 0.004859, -0.000871, 0.003707
        },
        {
            -0.012520, 0.050810, -0.009011, 0.047548, -0.004017, 0.042907,
            0.008695, 0.001516, 0.009104, -0.008846, 0.001809, -0.013983,
            -0.011094, -0.001634, -0.017303, 0.009154, -0.006757, 0.070531,
            -0.006558, 0.076428, -0.006340, 0.082915, -0.000088, -0.023212,
            -0.004341, -0.024961, -0.016001, 0.001710, -0.019778, 0.007570,
            -0.020429, 0.009951, -0.014522, 0.010210, -0.007391, 0.007042,
            -0.001308, 0.004341, 0.005353, 0.001610, 0.005891, 0.001536,
            0.006245, 0.001644, 0.000757, 0.004141, -0.000773, 0.005826,
            -0.000612, 0.009958, 0.003832, 0.011882, 0.006823, 0.013155,
            0.011092, 0.013664, 0.009832, 0.013340, 0.008152, 0.012909,
            0.005137, 0.011871, 0.003950, 0.010985, 0.002133, 0.008957,
            -0.000390, 0.006992, -0.001553, 0.005847, -0.000411, 0.003966,
            0.001653, 0.003067, 0.003783, 0.002139, 0.004913, 0.000683,
            0.005261, 0.000088, 0.005753, -0.000862, 0.005704, -0.001719,
            0.005603, -0.002173, 0.005106, -0.002993, 0.004705, -0.003404,
            0.004384, -0.003733, 0.003485, -0.004238, 0.003010, -0.004371,
            0.002285, -0.004560, 0.000962, -0.004629, 0.000490, -0.003688
        },
        {
            0.038567, -0.016137, 0.036381, -0.020333, 0.033271, -0.026304,
            0.002545, 0.033266, -0.004629, 0.048369, -0.006785, 0.056373,
            -0.004601, 0.039050, -0.003411, 0.029624, -0.003150, 0.027704,
            -0.003918, 0.025870, -0.004763, 0.023853, -0.005735, 0.019674,
            -0.005686, 0.018632, -0.005292, 0.017429, -0.004880, 0.012926,
            -0.004531, 0.009985, -0.003262, 0.002155, -0.002913, -0.002719,
            -0.002615, -0.006875, -0.000715, -0.005843, 0.000117, -0.008466,
            0.001397, -0.013118, 0.001912, -0.016752, 0.001956, -0.018189,
            0.001516, -0.019881, 0.000838, -0.020227, 0.000577, -0.020536,
            0.012111, -0.025600, 0.014705, -0.012579, 0.018164, 0.004781,
            0.017497, 0.007289, 0.015633, 0.007180, 0.010527, 0.005471,
            0.005917, 0.004557, 0.003345, 0.004048, 0.000238, 0.003455,
            -0.001079, 0.002530, -0.002440, 0.001575, -0.003866, -0.000102,
            -0.004305, -0.000412, -0.004925, -0.000701, -0.005276, -0.000405,
            -0.005225, -0.000120, -0.004139, 0.000935, -0.004176, 0.001589,
            -0.004205, 0.002111, -0.004332, 0.002340, -0.002685, 0.001453
        },
        {
            -0.002045, 0.010115, -0.001987, 0.010223, -0.001904, 0.010377,
            -0.001540, 0.010552, -0.001287, 0.010483, -0.000723, 0.010146,
            -0.000154, 0.009614, 0.000193, 0.009250, 0.000793, 0.008108,
            0.002777, -0.001507, 0.004959, -0.012084, 0.003578, -0.006954,
            0.005533, 0.000991, 0.010460, 0.017903, -0.000057, 0.072441,
            -0.003124, 0.082778, 0.004712, 0.003868, 0.001200, 0.000895,
            -0.001795, -0.001641, -0.002405, -0.002729, -0.002091, -0.003459,
            -0.001491, -0.004634, -0.001482, -0.006387, -0.001344, -0.006258,
            -0.000770, -0.003585, -0.000697, -0.001278, -0.000645, 0.000305,
            -0.000377, 0.004369, 0.000057, 0.003786, 0.000636, 0.003008,
            0.004828, 0.001844, 0.005564, 0.001315, 0.005402, 0.000406,
            0.004970, -0.000295, 0.004687, -0.000711, 0.003905, -0.001471,
            0.003611, -0.002761, 0.003307, -0.004092, 0.008707, -0.008484,
            0.009104, -0.013813, 0.008737, -0.024274, 0.001004, -0.029002,
            -0.003516, -0.027735, -0.013490, -0.009643, -0.003132, -0.000233,
            0.005155, 0.007296, 0.008811, 0.009153, 0.008194, 0.008211,
            0.006998, 0.006582, 0.003278, 0.005283, 0.001722, 0.004866,
            -0.000545, 0.004560, -0.001930, 0.002535, -0.002821, 0.001221,
            -0.003991, -0.000826, -0.004250, -0.001114, -0.004574, -0.001474,
            -0.004787, -0.000771, -0.004461, -0.000211, -0.003483, 0.000988,
            -0.003576, 0.001680, -0.003679, 0.002031, -0.006335, 0.003442
        }
    };
    private static final DateTimeFormatter LOG_NAME = DateTimeFormatter.ofPattern("uuuuMMdd-HHmmss");
    private static final DateTimeFormatter LOG_TIME = DateTimeFormatter.ofPattern("uuuu-MM-dd HH:mm:ss");

    private final Semaphore slots = new Semaphore(MAX_PLAYERS);
    private final ArrayBlockingQueue<Peer> pending = new ArrayBlockingQueue<>(MAX_PLAYERS);
    private final Map<Integer, Player> players = new LinkedHashMap<>();
    private final Path logPath;
    private final PrintWriter logFile;
    private boolean traceAttacks;
    private double moveSpeedScale;
    private int nextId;
    private long tick;
    private int dummyHp = DUMMY_MAX_HP;
    private long dummyRespawn;

    private ArenaServer(Path logPath, PrintWriter logFile, double moveSpeedScale) {
        this.logPath = logPath;
        this.logFile = logFile;
        this.moveSpeedScale = moveSpeedScale;
    }

    public static void main(String[] args) {
        boolean console = args.length > 0 && args[0].equals("--console");
        int start = console ? 1 : 0;
        try {
            if (args.length - start > 2) {
                throw new IllegalArgumentException("Usage: java ArenaServer.java [--console] [bind-address] [port]");
            }
            String host = args.length > start ? args[start] : "127.0.0.1";
            int port = args.length > start + 1 ? Integer.parseInt(args[start + 1]) : 7777;
            double moveSpeedScale = loadMoveSpeedScale();
            if (console) {
                Path directory = Files.createDirectories(Path.of("Logs", "JavaServer")).toAbsolutePath();
                String filename = "arena-" + LOG_NAME.format(LocalDateTime.now()) + "-" +
                        ProcessHandle.current().pid() + ".log";
                Path logPath = directory.resolve(filename);
                try (var logFile = new PrintWriter(Files.newBufferedWriter(logPath, StandardCharsets.UTF_8,
                        StandardOpenOption.CREATE_NEW), true)) {
                    new ArenaServer(logPath, logFile, moveSpeedScale).run(host, port);
                }
            } else {
                new ArenaServer(null, null, moveSpeedScale).run(host, port);
            }
        } catch (IOException | IllegalArgumentException failure) {
            System.err.println("Java arena could not run: " + failure.getMessage());
            System.exit(1);
        }
    }

    private static double loadMoveSpeedScale() throws IOException {
        var settings = new Properties();
        try (var reader = Files.newBufferedReader(CONFIG_PATH, StandardCharsets.UTF_8)) {
            settings.load(reader);
        } catch (NoSuchFileException missingConfig) {
            return DEFAULT_MOVE_SPEED_SCALE;
        }
        String value = settings.getProperty(MOVE_SPEED_PROPERTY);
        return value == null ? DEFAULT_MOVE_SPEED_SCALE : parseMoveSpeedScale(value.strip());
    }

    private static double parseMoveSpeedScale(String value) {
        double scale;
        try {
            scale = Double.parseDouble(value);
        } catch (NumberFormatException invalidNumber) {
            scale = Double.NaN;
        }
        if (!Double.isFinite(scale) || scale < MIN_MOVE_SPEED_SCALE || scale > MAX_MOVE_SPEED_SCALE) {
            throw new IllegalArgumentException(MOVE_SPEED_PROPERTY + " must be a number between " +
                    MIN_MOVE_SPEED_SCALE + " and " + MAX_MOVE_SPEED_SCALE + ".");
        }
        return scale;
    }

    private void run(String host, int port) throws IOException {
        try (var listener = new ServerSocket()) {
            try {
                listener.bind(new InetSocketAddress(host, port));
                try (var simulation = Executors.newSingleThreadScheduledExecutor()) {
                    log("Java arena listening on " + host + ":" + listener.getLocalPort() + " at " + TICK_RATE + " Hz");
                    log("Move speed scale: " + moveSpeedScale + "x");
                    simulation.scheduleAtFixedRate(this::advance, 0, 1000 / TICK_RATE, TimeUnit.MILLISECONDS);
                    if (logPath != null) {
                        log("Log file: " + logPath);
                        log("Type help for commands, or stop to shut down.");
                        Thread.startVirtualThread(() -> readCommands(listener, simulation));
                    }
                    acceptPeers(listener);
                }
            } catch (IOException failure) {
                log("Server error: " + failure.getMessage());
                throw failure;
            } finally {
                players.values().forEach(player -> player.peer.close());
                pending.forEach(Peer::close);
                log("Server stopped.");
            }
        }
    }

    private void acceptPeers(ServerSocket listener) throws IOException {
        while (!listener.isClosed()) {
            Socket socket;
            try {
                socket = listener.accept();
            } catch (SocketException failure) {
                if (listener.isClosed()) {
                    return;
                }
                throw failure;
            }
            if (!slots.tryAcquire()) {
                try (socket) {
                    socket.getOutputStream().write("ERROR FULL\n".getBytes(StandardCharsets.US_ASCII));
                } catch (IOException ignored) {
                    // The rejected peer can close before reading the response.
                }
                continue;
            }
            Peer peer = new Peer(socket);
            Thread.startVirtualThread(() -> handshake(peer));
        }
    }

    private void readCommands(ServerSocket listener, ScheduledExecutorService simulation) {
        var input = new BufferedReader(new InputStreamReader(System.in, StandardCharsets.UTF_8));
        try {
            String line;
            while (!listener.isClosed() && (line = input.readLine()) != null) {
                String command = line.strip().toLowerCase(Locale.ROOT);
                if (command.equals("stop") || command.equals("exit")) {
                    listener.close();
                    return;
                }
                if (!command.isEmpty()) {
                    simulation.submit(() -> handleCommand(command)).get();
                }
            }
        } catch (IOException | ExecutionException failure) {
            log("Console error: " + failure.getMessage());
        } catch (InterruptedException interrupted) {
            Thread.currentThread().interrupt();
        }
    }

    private void handleCommand(String command) {
        String[] words = command.split("\\s+", 2);
        if (words[0].equals("movespeed")) {
            try {
                if (words.length == 2) {
                    moveSpeedScale = parseMoveSpeedScale(words[1]);
                }
                log("Move speed scale: " + moveSpeedScale + "x");
            } catch (IllegalArgumentException invalidSpeed) {
                log("Usage: movespeed [multiplier]. " + invalidSpeed.getMessage());
            }
            return;
        }
        switch (command) {
            case "help" -> log("Commands: status | players | movespeed [multiplier] | trace on | trace off | " +
                    "kick <player-id> | log | stop");
            case "status" -> log("Online " + players.size() + "/" + MAX_PLAYERS + ", tick " + tick +
                    ", dummy HP " + dummyHp + "/" + DUMMY_MAX_HP + ", move speed " + moveSpeedScale + "x" +
                    ", attack trace " + (traceAttacks ? "on" : "off"));
            case "players" -> log("Online player IDs: " + players.keySet());
            case "trace on", "trace off" -> {
                traceAttacks = command.equals("trace on");
                log("Attack trace " + (traceAttacks ? "on" : "off"));
            }
            case "log" -> log("Log file: " + logPath);
            default -> {
                if (command.startsWith("kick ")) {
                    kick(command.substring(5).strip());
                } else {
                    log("Unknown command. Type help.");
                }
            }
        }
    }

    private void kick(String argument) {
        try {
            int id = Integer.parseInt(argument);
            Player player = players.get(id);
            if (player == null) {
                log("Player " + id + " is not online.");
            } else {
                player.peer.close();
                log("Kicked player " + id);
            }
        } catch (NumberFormatException invalidId) {
            log("Usage: kick <player-id>");
        }
    }

    private synchronized void log(String message) {
        String line = "[" + LOG_TIME.format(LocalDateTime.now()) + "] " + message;
        System.out.println(line);
        if (logFile != null) {
            logFile.println(line);
        }
    }

    private void handshake(Peer peer) {
        boolean admitted = false;
        try {
            peer.socket.setTcpNoDelay(true);
            peer.socket.setSoTimeout(5000);
            var input = new BufferedInputStream(peer.socket.getInputStream());
            String greeting = readLine(input);
            peer.rootMotionSnapshots = "HELLO 2".equals(greeting);
            if (!peer.rootMotionSnapshots && !"HELLO 1".equals(greeting)) {
                peer.socket.getOutputStream().write("ERROR VERSION\n".getBytes(StandardCharsets.US_ASCII));
                return;
            }
            if (!pending.offer(peer)) {
                return;
            }
            admitted = true;
            Thread.startVirtualThread(peer::write);
            String line;
            while ((line = readLine(input)) != null) {
                if (!peer.inbox.offer(line)) {
                    break;
                }
            }
        } catch (IOException ignored) {
            // A disconnected peer is removed on the next room tick.
        } finally {
            peer.close();
            if (!admitted) {
                slots.release();
            }
        }
    }

    private static String readLine(BufferedInputStream input) throws IOException {
        var line = new StringBuilder(48);
        int value;
        while ((value = input.read()) != -1) {
            if (value == '\n') {
                return line.toString().stripTrailing();
            }
            if (value > 127 || line.length() >= 96) {
                throw new IOException("Invalid input frame");
            }
            line.append((char) value);
        }
        return null;
    }

    private void advance() {
        tick++;
        players.values().removeIf(player -> {
            if (!player.peer.socket.isClosed()) {
                return false;
            }
            slots.release();
            log("Player " + player.id + " disconnected");
            return true;
        });
        if (players.isEmpty()) {
            dummyHp = DUMMY_MAX_HP;
            dummyRespawn = 0;
        }
        Peer peer;
        while ((peer = pending.poll()) != null) {
            if (peer.socket.isClosed()) {
                slots.release();
                continue;
            }
            int slot = 0;
            while (spawnOccupied(slot)) {
                slot++;
            }
            var player = new Player(peer, ++nextId, slot);
            players.put(player.id, player);
            peer.send("WELCOME " + player.id + " " + TICK_RATE + " " + PLAYBACK_SPEED);
            log("Player " + player.id + " joined (" + players.size() + "/" + MAX_PLAYERS + ")");
        }
        if (dummyHp == 0 && tick >= dummyRespawn) {
            dummyHp = DUMMY_MAX_HP;
        }
        for (Player player : players.values()) {
            drive(player);
        }
        if (!players.isEmpty() && tick % 2 == 0) {
            broadcastSnapshots();
        }
    }

    private boolean spawnOccupied(int slot) {
        for (Player player : players.values()) {
            if (player.slot == slot) {
                return true;
            }
        }
        return false;
    }

    private void drive(Player player) {
        player.moving = false;
        String line;
        for (int i = 0; i < 16 && (line = player.peer.inbox.poll()) != null; i++) {
            receive(player, line);
        }
        if (player.combo != 0 && tick < player.endTick) {
            int sample = (int) (tick - player.startTick);
            applyRootStep(player, ATTACK_ROOT_DELTAS[player.combo - 1], sample, 1);
        }
        if (player.combo != 0 && tick >= player.hitTick && !player.hitResolved) {
            player.hitResolved = true;
            resolveHit(player);
        }
        if (player.pendingAttack != 0 &&
                (tick > player.bufferUntil || (player.combo != 0 && tick >= player.comboEnd))) {
            acknowledge(player, player.pendingAttack, "EXPIRED");
            player.pendingAttack = 0;
        }
        if (player.combo != 0 && tick >= player.endTick) {
            player.combo = 0;
        }
        if (player.pendingAttack != 0 && canStart(player)) {
            startAttack(player, player.pendingAttack, player.pendingYaw);
            player.pendingAttack = 0;
        }
        if (player.combo == 0) {
            move(player);
        }
    }

    private void receive(Player player, String line) {
        String[] fields = line.split(" ");
        try {
            if (fields.length == 4 && fields[0].equals("MOVE")) {
                updateMove(player, Double.parseDouble(fields[2]), Double.parseDouble(fields[3]),
                        Long.parseLong(fields[1]));
            } else if (fields.length == 3 && fields[0].equals("ATTACK")) {
                requestAttack(player, Long.parseLong(fields[1]), Double.parseDouble(fields[2]));
            }
        } catch (NumberFormatException ignored) {
            // Malformed input cannot change room state.
        }
    }

    private void updateMove(Player player, double x, double z, long sequence) {
        if (sequence <= player.moveSequence || !Double.isFinite(x) || !Double.isFinite(z)
                || Math.abs(x) > 1.01 || Math.abs(z) > 1.01) {
            return;
        }
        double length = Math.max(1, Math.hypot(x, z));
        player.moveX = x / length;
        player.moveZ = z / length;
        player.moveSequence = sequence;
        player.lastMoveTick = tick;
    }

    private void move(Player player) {
        double input = tick - player.lastMoveTick <= INPUT_TIMEOUT_TICKS
                ? Math.hypot(player.moveX, player.moveZ) : 0;
        if (input >= 0.001) {
            player.yaw = Math.toDegrees(Math.atan2(player.moveX, player.moveZ));
            if (player.movePhase == MovePhase.IDLE || player.movePhase == MovePhase.STOP) {
                setMovePhase(player, MovePhase.START);
            } else if (player.movePhase == MovePhase.START &&
                    tick - player.movePhaseTick >= START_ROOT_DELTAS.length / 2) {
                setMovePhase(player, MovePhase.RUN);
            }
        } else if (player.movePhase == MovePhase.START || player.movePhase == MovePhase.RUN) {
            double firstStopStep = Math.hypot(STOP_ROOT_DELTAS[0], STOP_ROOT_DELTAS[1]);
            player.stopScale = player.lastMoveDistance / firstStopStep;
            setMovePhase(player, player.stopScale > 0 ? MovePhase.STOP : MovePhase.IDLE);
        } else if (player.movePhase == MovePhase.STOP &&
                tick - player.movePhaseTick >= STOP_ROOT_DELTAS.length / 2) {
            setMovePhase(player, MovePhase.IDLE);
        }

        player.lastMoveDistance = 0;
        long elapsed = tick - player.movePhaseTick;
        switch (player.movePhase) {
            case START -> applyRootStep(player, START_ROOT_DELTAS, (int) elapsed, input * moveSpeedScale);
            case RUN -> applyRunStep(player, elapsed, input * moveSpeedScale);
            case STOP -> applyRootStep(player, STOP_ROOT_DELTAS, (int) elapsed, player.stopScale);
            case IDLE -> { }
        }
    }

    private void setMovePhase(Player player, MovePhase phase) {
        player.movePhase = phase;
        player.movePhaseTick = tick;
    }

    private void applyRootStep(Player player, double[] deltas, int sample, double scale) {
        translateRootStep(player, deltas[sample * 2] * scale, deltas[sample * 2 + 1] * scale);
    }

    private void applyRunStep(Player player, long elapsed, double scale) {
        int cycleSamples = RUN_ROOT_DELTAS.length / 2;
        double phase = (elapsed * RUN_PLAYBACK_SCALE) % cycleSamples;
        int sample = (int) phase;
        int current = sample * 2;
        int next = ((sample + 1) % cycleSamples) * 2;
        // A slowed server tick can span the end of one baked sample and the start of the next.
        double currentPortion = Math.min(RUN_PLAYBACK_SCALE, 1 - (phase - sample));
        double nextPortion = RUN_PLAYBACK_SCALE - currentPortion;
        double x = RUN_ROOT_DELTAS[current] * currentPortion + RUN_ROOT_DELTAS[next] * nextPortion;
        double z = RUN_ROOT_DELTAS[current + 1] * currentPortion + RUN_ROOT_DELTAS[next + 1] * nextPortion;
        translateRootStep(player, x * scale, z * scale);
    }

    private void translateRootStep(Player player, double localX, double localZ) {
        double yaw = Math.toRadians(player.yaw);
        double sin = Math.sin(yaw);
        double cos = Math.cos(yaw);
        translate(player, localX * cos + localZ * sin, localZ * cos - localX * sin);
    }

    private void translate(Player player, double dx, double dz) {
        double x = bounded(player.x + dx);
        double z = bounded(player.z + dz);
        if (dummyHp > 0 && Math.hypot(x, z) < DUMMY_CLEARANCE) {
            return;
        }
        player.lastMoveDistance = Math.hypot(x - player.x, z - player.z);
        player.moving = player.lastMoveDistance > 0;
        player.x = x;
        player.z = z;
    }

    private static double bounded(double position) {
        return Math.clamp(position, -ARENA_HALF_WIDTH + 0.5, ARENA_HALF_WIDTH - 0.5);
    }

    private void requestAttack(Player player, long sequence, double yaw) {
        if (sequence <= player.attackSequence || !Double.isFinite(yaw)) {
            traceAttack(player, sequence, "IGNORED");
            return;
        }
        player.attackSequence = sequence;
        yaw %= 360;
        if (player.pendingAttack != 0) {
            acknowledge(player, player.pendingAttack, "SUPERSEDED");
            player.pendingAttack = 0;
        }
        if (canStart(player)) {
            startAttack(player, sequence, yaw);
        } else if (player.combo > 0 && player.combo < SWING_TICKS.length &&
                tick < player.comboStart && player.comboStart - tick <= BUFFER_TICKS) {
            player.pendingAttack = sequence;
            player.pendingYaw = yaw;
            player.bufferUntil = tick + BUFFER_TICKS;
            acknowledge(player, sequence, "BUFFERED");
        } else {
            acknowledge(player, sequence, "UNAVAILABLE");
        }
    }

    private boolean canStart(Player player) {
        return player.combo == 0 || player.combo < SWING_TICKS.length &&
                tick >= player.comboStart && tick < player.comboEnd;
    }

    private void startAttack(Player player, long sequence, double yaw) {
        int duration = SWING_TICKS[player.combo];
        setMovePhase(player, MovePhase.IDLE);
        player.lastMoveDistance = 0;
        player.combo++;
        player.yaw = yaw;
        player.startedSequence = sequence;
        player.startTick = tick;
        player.hitTick = tick + Math.round(duration * (player.combo == 4 ? 0.45 : 0.35));
        player.comboStart = tick + Math.round(duration * 0.70);
        player.comboEnd = tick + Math.round(duration * 0.90);
        player.endTick = tick + Math.round(duration * 0.95);
        player.hitResolved = false;
        acknowledge(player, sequence, "STARTED");
    }

    private void resolveHit(Player player) {
        double range = Math.hypot(player.x, player.z);
        double yaw = Math.toRadians(player.yaw);
        double facing = range < 0.001 ? 1 : (-player.x * Math.sin(yaw) - player.z * Math.cos(yaw)) / range;
        boolean hit = dummyHp > 0 && range <= ATTACK_RANGE && facing >= MIN_FACING_DOT;
        if (hit) {
            dummyHp = Math.max(0, dummyHp - DAMAGE[player.combo - 1]);
            if (dummyHp == 0) {
                dummyRespawn = tick + 3 * TICK_RATE;
            }
        }
        String result = hit ? "HIT" : "MISS";
        broadcast("RESULT " + player.id + " " + player.startedSequence + " " + result + " " + dummyHp);
        traceAttack(player, player.startedSequence, result + " dummyHP=" + dummyHp);
    }

    private void acknowledge(Player player, long sequence, String result) {
        player.peer.send("ACK " + sequence + " " + result);
        traceAttack(player, sequence, result);
    }

    private void traceAttack(Player player, long sequence, String result) {
        if (traceAttacks) {
            log("[Attack] tick=" + tick + " player=" + player.id + " sequence=" + sequence + " " + result);
        }
    }

    private void broadcastSnapshots() {
        String original = null;
        String withMotion = null;
        for (Player player : players.values()) {
            if (player.peer.rootMotionSnapshots) {
                if (withMotion == null) {
                    withMotion = snapshot(true);
                }
                player.peer.send(withMotion);
            } else {
                if (original == null) {
                    original = snapshot(false);
                }
                player.peer.send(original);
            }
        }
    }

    private String snapshot(boolean withMotion) {
        var data = new StringBuilder("STATE ").append(tick).append(' ').append(dummyHp);
        data.append(' ').append(players.size());
        for (Player player : players.values()) {
            data.append(String.format(Locale.ROOT, " %d %.3f %.3f %.2f %d %d %d %d",
                    player.id, player.x, player.z, player.yaw,
                    player.moving && player.combo == 0 && player.movePhase != MovePhase.STOP ? 1 : 0,
                    player.combo, player.startedSequence, tick - player.startTick));
            if (withMotion) {
                data.append(' ').append(player.movePhase.code).append(' ').append(tick - player.movePhaseTick);
            }
        }
        return data.toString();
    }

    private void broadcast(String line) {
        for (Player player : players.values()) {
            player.peer.send(line);
        }
    }

    private static final class Peer {
        final Socket socket;
        final ArrayBlockingQueue<String> inbox = new ArrayBlockingQueue<>(64);
        final ArrayBlockingQueue<String> outbox = new ArrayBlockingQueue<>(64);
        boolean rootMotionSnapshots;

        Peer(Socket socket) {
            this.socket = socket;
        }

        void send(String message) {
            if (!outbox.offer(message)) {
                close();
            }
        }

        void write() {
            try (var writer = new BufferedWriter(new OutputStreamWriter(socket.getOutputStream(), StandardCharsets.US_ASCII))) {
                while (!socket.isClosed()) {
                    String line = outbox.poll(1, TimeUnit.SECONDS);
                    if (line != null) {
                        writer.write(line);
                        writer.newLine();
                        writer.flush();
                    }
                }
            } catch (InterruptedException interrupted) {
                Thread.currentThread().interrupt();
            } catch (IOException ignored) {
                // The socket is closed below and removed by the simulation.
            } finally {
                close();
            }
        }

        void close() {
            try {
                socket.close();
            } catch (IOException ignored) {
                // Closing an already disconnected socket requires no further action.
            }
        }
    }

    private enum MovePhase {
        IDLE(0), START(1), RUN(2), STOP(3);

        final int code;

        MovePhase(int code) {
            this.code = code;
        }
    }

    private static final class Player {
        final Peer peer;
        final int id;
        final int slot;
        double x, z, yaw, moveX, moveZ;
        long moveSequence, lastMoveTick, attackSequence, startedSequence;
        long startTick, hitTick, comboStart, comboEnd, endTick, pendingAttack, bufferUntil;
        double pendingYaw;
        MovePhase movePhase = MovePhase.IDLE;
        long movePhaseTick;
        double lastMoveDistance, stopScale;
        int combo;
        boolean moving, hitResolved;

        Player(Peer peer, int id, int slot) {
            this.peer = peer;
            this.id = id;
            this.slot = slot;
            double angle = slot * Math.PI / 4;
            x = 2 * Math.sin(angle);
            z = -2 * Math.cos(angle);
            yaw = -Math.toDegrees(angle);
        }
    }
}
