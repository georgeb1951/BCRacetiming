/* BC Race Timing leaderboard: polls the results API every RefreshSeconds and redraws. No dependencies. */
(function () {
  "use strict";

  function el(tag, attrs, text) {
    var e = document.createElement(tag);
    if (attrs) for (var k in attrs) if (attrs.hasOwnProperty(k)) e.setAttribute(k, attrs[k]);
    if (text !== undefined && text !== null) e.textContent = text;
    return e;
  }

  function Board(root) {
    this.root = root;
    this.api = root.getAttribute("data-api");
    this.eventId = root.getAttribute("data-event");
    var known = ["overall", "male", "female", "agegroup"];
    this.views = (root.getAttribute("data-views") || known.join(",")).split(",").filter(function (v) { return known.indexOf(v) >= 0; });
    if (!this.views.length) this.views = known;
    this.view = this.views[0];
    this.top = parseInt(root.getAttribute("data-top"), 10) || 0;          // show first N (0 = all)
    this.rotate = parseInt(root.getAttribute("data-rotate"), 10) || 0;   // seconds per report, 0 = off
    this.rotateTimer = null;
    this.pausedUntil = 0;
    this.pinnedRace = root.getAttribute("data-race") || null;   // module pinned to one race
    this.race = this.pinnedRace;
    this.pageRefresh = parseInt(root.getAttribute("data-refresh"), 10) || 0;   // per-page override
    this.refresh = 30;
    this.timer = null;
    this.search = "";
    this.build();
    this.load();
    this.scheduleRotate();
  }

  /* Rotation: step through the chosen reports; with all races shown, then on to the next race.
     Any click or search by a visitor pauses rotation for two minutes. */
  var PAUSE_MS = 120000;

  Board.prototype.pause = function () {
    if (this.rotate) this.pausedUntil = Date.now() + PAUSE_MS;
  };

  Board.prototype.scheduleRotate = function () {
    var self = this;
    if (!this.rotate) return;
    clearTimeout(this.rotateTimer);
    this.rotateTimer = setTimeout(function () { self.next(); }, this.rotate * 1000);
  };

  Board.prototype.next = function () {
    if (Date.now() >= this.pausedUntil && !this.search) {
      var i = this.views.indexOf(this.view) + 1;
      var races = (this.data && this.data.Races) || [];
      if (i >= this.views.length) {
        i = 0;
        if (!this.pinnedRace && races.length > 1) {
          var r = races.indexOf(this.race) + 1;
          this.race = races[r >= races.length ? 0 : r];
        }
      }
      if (this.views.length > 1 || (!this.pinnedRace && races.length > 1)) {
        this.view = this.views[i];
        this.load();
      }
    }
    this.scheduleRotate();
  };

  Board.prototype.build = function () {
    var self = this;
    this.title = el("h2", { "class": "bcrt-title" });
    this.status = el("div", { "class": "bcrt-status" });
    this.raceBar = el("div", { "class": "bcrt-races", role: "tablist" });
    this.viewBar = el("div", { "class": "bcrt-views", role: "tablist" });
    var labels = { overall: "Overall", male: "Overall Male", female: "Overall Female", agegroup: "Age Groups" };
    this.views.forEach(function (v) {
      var b = el("button", { type: "button", "data-view": v, "class": "btn btn-sm btn-outline-primary" }, labels[v]);
      b.addEventListener("click", function () { self.pause(); self.view = v; self.load(); });
      self.viewBar.appendChild(b);
    });
    if (this.views.length < 2) this.viewBar.style.display = "none";
    var find = el("input", { type: "search", placeholder: "Find name or bib", "class": "bcrt-find form-control form-control-sm", "aria-label": "Find name or bib" });
    find.addEventListener("input", function () { self.pause(); self.search = find.value.toLowerCase(); self.render(); });
    this.table = el("div", { "class": "bcrt-table", "aria-live": "polite" });
    [this.title, this.status, this.raceBar, this.viewBar, find, this.table].forEach(function (n) { self.root.appendChild(n); });
  };

  Board.prototype.load = function () {
    var self = this;
    clearTimeout(this.timer);
    var url = this.api + "Results/Leaderboard?eventId=" + encodeURIComponent(this.eventId) + "&view=" + this.view +
      (this.race ? "&race=" + encodeURIComponent(this.race) : "");
    fetch(url, { headers: { Accept: "application/json" }, cache: "no-store" })
      .then(function (r) { if (!r.ok) throw new Error(r.status); return r.json(); })
      .then(function (data) {
        self.data = data;
        self.refresh = Math.max(5, self.pageRefresh || data.RefreshSeconds || 30);
        if (!self.race && data.Races && data.Races.length) { self.race = data.Races[0]; return self.load(); }
        self.render();
        self.status.textContent = "Updated " + new Date().toLocaleTimeString() +
          (data.LastDataUtc ? " \u00b7 last timing data " + new Date(data.LastDataUtc).toLocaleTimeString() : "") +
          " \u00b7 refreshes every " + self.refresh + "s" +
          (self.rotate ? (Date.now() < self.pausedUntil ? " \u00b7 rotation paused" : " \u00b7 rotates every " + self.rotate + "s") : "");
        self.status.className = "bcrt-status text-muted";
      })
      .catch(function () {
        self.status.textContent = "Can't reach results right now. Retrying\u2026";
        self.status.className = "bcrt-status bcrt-error";
      })
      .then(function () { self.timer = setTimeout(function () { self.load(); }, self.refresh * 1000); });
  };

  Board.prototype.render = function () {
    var self = this, d = this.data;
    if (!d) return;
    this.title.textContent = this.pinnedRace ? d.Event + " \u00b7 " + this.pinnedRace : d.Event;

    this.raceBar.innerHTML = "";
    this.raceBar.style.display = this.pinnedRace ? "none" : "";
    (d.Races || []).forEach(function (r) {
      var b = el("button", { type: "button", "class": "btn btn-sm " + (r === self.race ? "btn-primary" : "btn-outline-primary"), "aria-selected": r === self.race ? "true" : "false" }, r);
      b.addEventListener("click", function () { self.pause(); self.race = r; self.load(); });
      self.raceBar.appendChild(b);
    });
    Array.prototype.forEach.call(this.viewBar.children, function (b) {
      var on = b.getAttribute("data-view") === self.view;
      b.setAttribute("aria-selected", on ? "true" : "false");
      b.className = "btn btn-sm " + (on ? "btn-primary" : "btn-outline-primary");
    });

    var rows = (d.Results || []).filter(function (x) {
      return !self.search || String(x.Bib) === self.search || (x.Name || "").toLowerCase().indexOf(self.search) >= 0;
    });

    this.table.innerHTML = "";
    if (!rows.length) { this.table.appendChild(el("p", { "class": "bcrt-empty" }, "No finishers yet.")); return; }

    var placeKey = this.view === "male" || this.view === "female" ? "GenderPlace" : this.view === "agegroup" ? "AgeGroupPlace" : "OverallPlace";
    var showChip = rows.some(function (x) { return x.ChipTime && x.ChipTime !== x.GunTime; });

    if (this.view === "agegroup") {
      var groups = [], byKey = {};
      rows.forEach(function (x) {
        var k = (x.Gender === "F" ? "Female " : "Male ") + x.AgeGroup;
        if (!byKey[k]) { byKey[k] = []; groups.push(k); }
        byKey[k].push(x);
      });
      groups.forEach(function (k) {
        var label = k.replace(/^(Male|Female) (Male|Female) /, "$2 ");
        self.table.appendChild(el("h3", { "class": "bcrt-group" }, label));
        self.table.appendChild(self.grid(self.limit(byKey[k]), placeKey, showChip));
      });
    } else {
      this.table.appendChild(this.grid(this.limit(rows), placeKey, showChip));
    }
  };

  /* Top-N applies only while not searching, so a search can still find anyone. */
  Board.prototype.limit = function (rows) {
    return this.top > 0 && !this.search ? rows.slice(0, this.top) : rows;
  };

  Board.prototype.grid = function (rows, placeKey, showChip) {
    var t = el("table", { "class": "table table-striped table-sm" }), head = el("tr");
    var cols = [["Place", placeKey], ["Bib", "Bib"], ["Name", "Name"], ["Age", "Age"], ["Sex", "Gender"], ["From", null]];
    if (placeKey !== "OverallPlace") cols.push(["Overall", "OverallPlace"]);
    cols.push(["Gun Time", "GunTime"]);
    if (showChip) cols.push(["Chip Time", "ChipTime"]);
    cols.forEach(function (c) { head.appendChild(el("th", { scope: "col" }, c[0])); });
    var thead = el("thead"); thead.appendChild(head); t.appendChild(thead);
    var body = el("tbody");
    rows.forEach(function (x) {
      var tr = el("tr");
      cols.forEach(function (c) {
        var v = c[1] ? x[c[1]] : [x.City, x.State].filter(Boolean).join(", ");
        tr.appendChild(el("td", c[1] === "GunTime" || c[1] === "ChipTime" ? { "class": "bcrt-time" } : null, v === null || v === undefined ? "" : v));
      });
      body.appendChild(tr);
    });
    t.appendChild(body);
    return t;
  };

  /* Use the theme's link color as the accent, so buttons match the site even without Bootstrap.
     Only links near the leaderboard are considered, and light colors (e.g. white menu links on a
     dark header) are skipped so text on a white page always stays readable. */
  function luminance(rgb) {
    var m = /rgba?\((\d+),\s*(\d+),\s*(\d+)(?:,\s*([\d.]+))?/.exec(rgb || "");
    if (!m || (m[4] !== undefined && parseFloat(m[4]) < 0.5)) return null;
    return (0.2126 * m[1] + 0.7152 * m[2] + 0.0722 * m[3]) / 255;
  }

  function themeAccent(root) {
    try {
      var scope = root.closest(".DnnModule") || root.closest("#dnn_ContentPane") || document.querySelector("#dnn_ContentPane") || document.body;
      var links = Array.prototype.slice.call(scope.querySelectorAll("a[href]")).concat(Array.prototype.slice.call(document.querySelectorAll("#dnn_ContentPane a[href], main a[href]")));
      for (var i = 0; i < links.length; i++) {
        var c = getComputedStyle(links[i]).color, l = luminance(c);
        if (l !== null && l < 0.55) { root.style.setProperty("--bcrt-accent", c); return; }
      }
    } catch (e) { /* keep the CSS default */ }
  }

  function start(root) {
    if (root.getAttribute("data-started")) return;
    root.setAttribute("data-started", "1");
    try {
      themeAccent(root);
      new Board(root);
    } catch (e) {
      root.textContent = "Leaderboard error: " + (e && e.message ? e.message : e);
    }
  }

  function init() {
    Array.prototype.forEach.call(document.querySelectorAll(".bcrt-board[data-event]"), start);
  }

  /* Start now, on load, and whenever DNN swaps page content (partial postbacks), so a
     button click on the admin screen never leaves an empty leaderboard. */
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", init); else init();
  window.addEventListener("load", init);
  if (window.MutationObserver) new MutationObserver(init).observe(document.documentElement, { childList: true, subtree: true });
  try {
    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager)
      Sys.WebForms.PageRequestManager.getInstance().add_endRequest(init);
  } catch (e) { /* not using MS AJAX */ }
})();
