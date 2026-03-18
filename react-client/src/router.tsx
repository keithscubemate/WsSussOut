import {
    createRootRoute,
    createRoute,
    createRouter,
    Link,
    Outlet,
} from '@tanstack/react-router'
import { SignalRPanel } from './panels/SignalRPanel'
import { PollingPanel } from './panels/PollingPanel'

// ── Root layout ──────────────────────────────────────────────────────────────

const rootRoute = createRootRoute({
    component: () => (
        <>
            <nav>
                <span className="title">WsSussOut</span>
                <Link to="/signalr" activeProps={{ className: 'active' }}>SignalR</Link>
                <Link to="/polling" activeProps={{ className: 'active' }}>Polling</Link>
                <Link to="/compare" activeProps={{ className: 'active' }}>Compare</Link>
            </nav>
            <main>
                <Outlet />
            </main>
        </>
    ),
})

// ── Index — redirect to /signalr ─────────────────────────────────────────────

const indexRoute = createRoute({
    getParentRoute: () => rootRoute,
    path: '/',
    component: () => {
        // Simple redirect via replace
        window.location.replace('/signalr')
        return null
    },
})

// ── /signalr ─────────────────────────────────────────────────────────────────

const signalrRoute = createRoute({
    getParentRoute: () => rootRoute,
    path: '/signalr',
    component: () => (
        <div>
            <h2>SignalR (WebSocket Push)</h2>
            <div className="panels">
                <SignalRPanel />
            </div>
        </div>
    ),
})

// ── /polling ─────────────────────────────────────────────────────────────────

const pollingRoute = createRoute({
    getParentRoute: () => rootRoute,
    path: '/polling',
    component: () => (
        <div>
            <h2>REST Polling</h2>
            <div className="panels">
                <PollingPanel />
            </div>
        </div>
    ),
})

// ── /compare ─────────────────────────────────────────────────────────────────

const compareRoute = createRoute({
    getParentRoute: () => rootRoute,
    path: '/compare',
    component: () => (
        <div>
            <h2>Compare: SignalR vs Polling</h2>
            <div className="panels">
                <SignalRPanel />
                <PollingPanel />
            </div>
        </div>
    ),
})

// ── Router ───────────────────────────────────────────────────────────────────

const routeTree = rootRoute.addChildren([
    indexRoute,
    signalrRoute,
    pollingRoute,
    compareRoute,
])

export const router = createRouter({ routeTree })

declare module '@tanstack/react-router' {
    interface Register {
        router: typeof router
    }
}
