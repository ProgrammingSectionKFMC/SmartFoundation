const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");

const source = fs.readFileSync(path.join(__dirname, "../wwwroot/js/sf-table.js"), "utf8");

// Loads the real sf-table.js with a minimal browser and returns its Alpine component.
function createTable({ rows, selected, customActions = [] }) {
    let factory;
    const listeners = {};
    const element = () => ({ style: {}, setAttribute() {}, appendChild() {}, addEventListener() {} });
    const document = {
        readyState: "complete",
        addEventListener: (name, fn) => (listeners[name] ??= []).push(fn),
        querySelector: () => null,
        querySelectorAll: () => [],
        getElementById: () => null,
        createElement: element,
        head: element(),
        body: element(),
        documentElement: element()
    };
    const window = {
        document,
        addEventListener() {},
        location: { pathname: "/", origin: "http://localhost", search: "" },
        Alpine: { data: (name, fn) => { if (name === "sfTable") factory = fn; } }
    };
    window.window = window;
    const context = vm.createContext(Object.assign(window, {
        Alpine: window.Alpine, console, setTimeout, clearTimeout, requestAnimationFrame: () => 0, URL, URLSearchParams,
        MutationObserver: class { observe() {} disconnect() {} }
    }));
    vm.runInContext(source, context);
    (listeners["alpine:init"] || []).forEach(fn => fn());
    assert.ok(factory, "sfTable component was not registered");

    const table = factory({ rowIdField: "ticketID", toolbar: { customActions } });
    table.allRows = rows;
    table.filteredRows = rows;
    table.selectedKeys = new Set(selected);
    return table;
}

const rows = [
    { ticketID: 1, ticketStatusCode: "NEW", canSupervise: true },
    { ticketID: 2, ticketStatusCode: "NEW", canSupervise: false },
    { ticketID: 3, ticketStatusCode: "NEW" }
];

const closeAction = {
    label: "close",
    placement: "ActionsMenu",
    guards: {
        disableWhenAny: [{ field: "ticketStatusCode", op: "neq", value: "NEW", message: "wrong status" }],
        hideWhenAny: [{ field: "canSupervise", op: "eq", value: false, message: "other unit" }]
    }
};

test("hides the action when the selected row matches a hide rule", () => {
    assert.equal(createTable({ rows, selected: [2] }).isActionHidden(closeAction), true);
});

test("shows the action when the selected row does not match a hide rule", () => {
    assert.equal(createTable({ rows, selected: [1] }).isActionHidden(closeAction), false);
});

test("shows the action when nothing is selected", () => {
    assert.equal(createTable({ rows, selected: [] }).isActionHidden(closeAction), false);
});

test("shows the action when the row has no scope flag", () => {
    assert.equal(createTable({ rows, selected: [3] }).isActionHidden(closeAction), false);
});

test("never hides an action without hide rules", () => {
    const table = createTable({ rows, selected: [2] });
    assert.equal(table.isActionHidden({ label: "plain" }), false);
    assert.equal(table.isActionHidden({ guards: { disableWhenAny: [{ field: "ticketStatusCode", op: "eq", value: "NEW" }] } }), false);
});

test("a hide rule also blocks running the action", () => {
    const result = createTable({ rows, selected: [2] }).evalGuards(closeAction);
    assert.equal(result.allowed, false);
    assert.equal(result.message, "other unit");
});

test("disable rules keep working beside hide rules", () => {
    const paused = [{ ticketID: 1, ticketStatusCode: "PAUSED", canSupervise: true }];
    const table = createTable({ rows: paused, selected: [1] });
    assert.equal(table.isActionHidden(closeAction), false);
    assert.equal(table.evalGuards(closeAction).message, "wrong status");
    assert.equal(createTable({ rows, selected: [1] }).evalGuards(closeAction).allowed, true);
});

test("the actions menu disappears when every item in it is hidden", () => {
    assert.equal(createTable({ rows, selected: [2], customActions: [closeAction] }).hasToolbarMenuActions(), false);
    assert.equal(createTable({ rows, selected: [1], customActions: [closeAction] }).hasToolbarMenuActions(), true);
});

test("row actions are filtered for their own row, whatever is selected", () => {
    const actions = [
        { ...closeAction, label: "main", placement: "RowEnd" },
        { ...closeAction, label: "more", placement: "RowEndMenu" }
    ];
    const table = createTable({ rows, selected: [1], customActions: actions });

    assert.deepEqual(Array.from(table.visibleRowEndActions(rows[0]), x => x.action.label), ["main"]);
    assert.deepEqual(Array.from(table.visibleRowEndMenuActions(rows[0]), x => x.action.label), ["more"]);
    assert.equal(table.visibleRowEndActions(rows[1]).length, 0);
    assert.equal(table.visibleRowEndMenuActions(rows[1]).length, 0);
});

test("row actions without hide rules stay visible on every row", () => {
    const table = createTable({ rows, selected: [], customActions: [{ label: "plain", placement: "RowEnd" }] });
    rows.forEach(row => assert.equal(table.visibleRowEndActions(row).length, 1));
});
