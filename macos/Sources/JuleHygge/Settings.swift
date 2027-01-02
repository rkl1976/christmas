import Foundation

/// Same keys and format as the Windows version's settings.ini, stored in
/// ~/Library/Application Support/JuleHygge/settings.ini (JULE_SETTINGS overrides the path, handy for tests).
final class Settings {
    var snow = true, snowGround = true, santa = true, nisser = true, lights = true,
        pauseFullscreen = true, snowman = true, allScreens = true, plow = true, skiers = true,
        cameraPausesScreens = true, windowSnow = true, cameraHat = true, cameraFront = true, cameraBeard = true, cameraSuit = true,
        sound = false, plowSound = false   // lyd er slået fra, indtil man selv slår den til
    var season = 0
    var greetingYear = 0

    func canGreet(_ year: Int) -> Bool {
        guard greetingYear < year, let firstRun else { return false }
        let first = JuleClock.parts(firstRun)
        return first.year < year || (first.year == year && first.month == 1 && first.day == 1)
    }
    var theme = 0              // 0 = jul, 1 = efterår, 2 = de dødes dag (Theme)
    var kite = true            // efterårets drage
    var cameraHalloween = 1    // Halloween i kameraet: 0 = ingen udklædning, 1 = heksehat, 2 = græskarhoved
    var carnival = 0           // karnevallets form: 0 = automatisk efter sprog og land, 1 = Rio, 2 = Rhinlandet (Carnival)
    var folk = 0               // 0 = automatisk efter sprog og land, ellers 1 nisser, 2 alfer, 3 Wichtel, 4 kabouters, 5 päkapikud (Folk)
    var statsConsent = false, statsDay = ""
    var autoUpdate = true      // install new GitHub releases by itself
    var lastVersion = ""       // the version that ran last time, to announce an update
    var language = ""          // the menu's language: empty = automatic, or a code such as "en" (Lang)
    var snowLevel = 3          // 0 = let, 1 = normal, 2 = snestorm, 3 = skiftende vejr (Weather), som er standard
    var nisseCount = 3         // pr. skærm
    var powerSave = 2          // 0 = fra, 1 = altid til, 2 = kun på batteri
    var soundLevel = 1         // 0 = lav, 1 = middel, 2 = høj
    var autostart = true   // "Start ved login": the installed app keeps its login item while this is on (Controller.ensureAutostart)
    var windowLights = false   // cluster lights round the edges of the windows on the desktop (WindowLights.swift)
    var lightStyle = 0         // the Christmas string: 0 = coloured bulbs, 1 warm white, 2 small warm lights, 3 icicles, 4 spruce garland, 5 American (LightStyles)
    var frameRate = 20         // billeder/s når scenen er rolig (12, 20, 30 eller 60)
    var snowmanSeenStage = 0
    var ofrendaSeconds = 0.0   // how long the ofrenda (De dødes dag) has been built on: a step for every hour the app runs
    var calendarYear = 0
    var firstRun: Date? = nil, lastDoorNotice: Date? = nil
    var openedDoors = Set<Int>()
    /// The global hotkeys, one per action in the order of Hotkeys.names, as text ("Ctrl+Alt+Shift+H"; empty = none).
    /// A key missing from the file keeps its default, as on Windows.
    var hotkeys = Hotkeys.defaults
    private var loadFailed = false

    static var fileURL: URL {
        if let p = ProcessInfo.processInfo.environment["JULE_SETTINGS"], !p.isEmpty { return URL(fileURLWithPath: p) }
        return FileManager.default.homeDirectoryForCurrentUser
            .appendingPathComponent("Library/Application Support/JuleHygge/settings.ini")
    }

    static func load() -> Settings {
        let s = Settings()
        var d = [String: String]()
        if FileManager.default.fileExists(atPath: fileURL.path) {
            // If the file exists but cannot be read, run on defaults and never save over it.
            if let text = try? String(contentsOf: fileURL, encoding: .utf8) {
                for line in text.split(whereSeparator: \.isNewline) {
                    if let i = line.firstIndex(of: "="), i != line.startIndex {
                        d[line[..<i].trimmingCharacters(in: .whitespaces)] = line[line.index(after: i)...].trimmingCharacters(in: .whitespaces)
                    }
                }
            } else { s.loadFailed = true }
        }
        func b(_ k: String, _ def: Bool) -> Bool { d[k].map { $0 == "1" } ?? def }
        func i(_ k: String, _ def: Int) -> Int { d[k].flatMap { Int($0) } ?? def }
        s.snow = b("Snow", s.snow)
        s.snowGround = b("SnowGround", s.snowGround)
        s.santa = b("Santa", s.santa)
        s.nisser = b("Nisser", s.nisser)
        s.lights = b("Lights", s.lights)
        s.pauseFullscreen = b("PauseFullscreen", s.pauseFullscreen)
        s.snowman = b("Snowman", s.snowman)
        s.allScreens = b("AllScreens", s.allScreens)
        s.skiers = b("Skiers", s.skiers)
        s.plow = b("Plow", s.plow)
        s.windowSnow = b("WindowSnow", s.windowSnow)
        s.cameraHat = b("CameraHat", s.cameraHat)
        s.cameraFront = b("CameraFront", s.cameraFront)
        s.cameraBeard = b("CameraBeard", s.cameraBeard)
        s.cameraSuit = b("CameraSuit", s.cameraSuit)
        s.sound = b("Sound", s.sound)
        s.cameraPausesScreens = b("CameraPausesScreens", s.cameraPausesScreens)
        s.plowSound = b("PlowSound", s.plowSound)
        s.soundLevel = max(0, min(2, i("SoundLevel", s.soundLevel)))
        s.lightStyle = max(0, min(LightStyles.count - 1, i("LightStyle", s.lightStyle)))
        s.autostart = b("Autostart", s.autostart)
        s.windowLights = b("WindowLights", s.windowLights)
        s.snowLevel = max(0, min(3, i("SnowLevel", s.snowLevel)))
        s.nisseCount = max(1, min(12, i("NisseCount", s.nisseCount)))
        s.powerSave = max(0, min(2, i("PowerSave", s.powerSave)))
        s.frameRate = [12, 20, 30, 60].contains(i("FrameRate", 20)) ? i("FrameRate", 20) : 20
        s.greetingYear = i("GreetingYear", 0)
        s.season = i("Season", 0)
        s.theme = (0...6).contains(i("Theme", 0)) ? i("Theme", 0) : 0
        s.kite = b("Kite", s.kite)
        s.cameraHalloween = max(0, min(2, i("CameraHalloween", s.cameraHalloween)))
        s.folk = Folk(rawValue: i("Folk", s.folk)) != nil ? i("Folk", s.folk) : 0
        s.carnival = Carnival(rawValue: i("Carnival", s.carnival)) != nil ? i("Carnival", s.carnival) : 0
        s.statsConsent = b("StatsV1", false)
        s.statsDay = d["StatsV1Day"] ?? ""
        s.autoUpdate = b("AutoUpdate", s.autoUpdate)
        s.lastVersion = d["LastVersion"] ?? ""
        s.language = d["Language"] ?? ""
        Lang.setting = s.language
        s.snowmanSeenStage = i("SnowmanSeenStage", 0)
        s.ofrendaSeconds = max(0, Double(d["OfrendaSeconds"] ?? "") ?? 0)
        s.calendarYear = i("CalendarYear", 0)
        s.firstRun = d["FirstRun"].flatMap(JuleClock.parse)
        s.lastDoorNotice = d["LastDoorNotice"].flatMap(JuleClock.parse)
        if let od = d["OpenedDoors"] {
            for part in od.split(separator: ",") { if let n = Int(part), (1...24).contains(n) { s.openedDoors.insert(n) } }
        }
        for (k, name) in Hotkeys.names.enumerated() { if let hk = d[name] { s.hotkeys[k] = Hotkeys.normal(hk) } }
        return s
    }

    func save() {
        if loadFailed { return }
        func b(_ v: Bool) -> String { v ? "1" : "0" }
        func ds(_ d: Date?) -> String { d.map(JuleClock.format) ?? "" }
        let lines = [
            "Snow=" + b(snow), "SnowGround=" + b(snowGround), "Santa=" + b(santa),
            "Nisser=" + b(nisser), "Lights=" + b(lights), "PauseFullscreen=" + b(pauseFullscreen),
            "Snowman=" + b(snowman), "AllScreens=" + b(allScreens), "Plow=" + b(plow), "Skiers=" + b(skiers), "WindowSnow=" + b(windowSnow), "CameraHat=" + b(cameraHat), "CameraFront=" + b(cameraFront), "CameraBeard=" + b(cameraBeard), "CameraSuit=" + b(cameraSuit), "Sound=" + b(sound), "CameraPausesScreens=" + b(cameraPausesScreens), "PlowSound=" + b(plowSound), "SoundLevel=\(soundLevel)", "LightStyle=\(lightStyle)", "WindowLights=" + b(windowLights), "Autostart=" + b(autostart),
            "SnowLevel=\(snowLevel)", "NisseCount=\(nisseCount)", "PowerSave=\(powerSave)", "FrameRate=\(frameRate)",
            "GreetingYear=\(greetingYear)", "Season=\(season)", "Theme=\(theme)", "Kite=" + b(kite), "CameraHalloween=\(cameraHalloween)", "Folk=\(folk)", "Carnival=\(carnival)", "StatsV1=" + b(statsConsent), "StatsV1Day=" + statsDay, "AutoUpdate=" + b(autoUpdate), "LastVersion=" + lastVersion, "Language=" + language,
            "SnowmanSeenStage=\(snowmanSeenStage)", "OfrendaSeconds=\(Int(ofrendaSeconds))", "CalendarYear=\(calendarYear)",
            "FirstRun=" + ds(firstRun), "LastDoorNotice=" + ds(lastDoorNotice),
            "OpenedDoors=" + openedDoors.sorted().map(String.init).joined(separator: ","),
        ] + zip(Hotkeys.names, hotkeys).map { $0 + "=" + $1 }
        do {
            try FileManager.default.createDirectory(at: Settings.fileURL.deletingLastPathComponent(), withIntermediateDirectories: true)
            // atomically: written to a temp file and swapped in, so a crash never leaves half a file
            try (lines.joined(separator: "\n") + "\n").write(to: Settings.fileURL, atomically: true, encoding: .utf8)
        } catch { ErrorLog.write("save settings: \(error)") }
    }
}

private final class StatsTransport: NSObject, URLSessionTaskDelegate {
    func urlSession(_ session: URLSession, task: URLSessionTask, willPerformHTTPRedirection response: HTTPURLResponse,
                    newRequest request: URLRequest, completionHandler: @escaping (URLRequest?) -> Void) {
        completionHandler(nil)
    }
}

extension Settings {
    func reportDailyStats() {
        guard statsConsent, ProcessInfo.processInfo.environment["JULE_STATS_PREVIEW"] == "1" else { return }
        let day = String(Int(Date().timeIntervalSince1970 / 86400))
        guard statsDay != day else { return }
        let themes = ["christmas", "autumn", "day-of-the-dead", "halloween", "new-year", "carnival", "winter"]
        let languages = ["da", "de", "en", "es", "es-MX", "fr", "it", "nl", "pt", "pt-BR", "sv"]
        let report = ["app":"desktop-hygge", "platform":"macos", "channel":"github",
                      "version":String(describing: Updater.current),
                      "theme":themes.indices.contains(theme) ? themes[theme] : "unknown",
                      "language":languages.first { $0.lowercased() == Lang.code } ?? "unknown",
                      "id":UUID().uuidString.lowercased().replacingOccurrences(of:"-", with:"")]
        guard let body = try? JSONSerialization.data(withJSONObject: report),
              let url = URL(string:"https://app-insights-hub.rkl-3b2.workers.dev/v1/daily") else { return }
        statsDay = day
        save()
        var request = URLRequest(url:url, timeoutInterval:8)
        request.httpMethod = "POST"
        request.httpBody = body
        request.setValue("application/json", forHTTPHeaderField:"Content-Type")
        let config = URLSessionConfiguration.ephemeral
        config.httpShouldSetCookies = false
        config.urlCredentialStorage = nil
        let session = URLSession(configuration:config, delegate:StatsTransport(), delegateQueue:nil)
        session.dataTask(with:request) { _,_,_ in }.resume()
        session.finishTasksAndInvalidate()
    }
}
