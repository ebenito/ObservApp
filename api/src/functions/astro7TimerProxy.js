const { app } = require('@azure/functions');
const { fetchUpstream, problem } = require('../shared/proxy');

// GET /api/astro-7timer-proxy?lat={lat}&lon={lon}
// Proxy específico para 7Timer, evita problemas CORS en WASM.
app.http('astro-7timer-proxy', {
    route: 'astro-7timer-proxy',
    methods: ['GET'],
    authLevel: 'anonymous',
    handler: async (request, context) => {
        const lat = Number(request.query.get('lat'));
        const lon = Number(request.query.get('lon'));

        if (!Number.isFinite(lat) || lat < -90 || lat > 90 || !Number.isFinite(lon) || lon < -180 || lon > 180) {
            return problem(400, 'Coordenadas no válidas');
        }

        const latValue = lat.toString();
        const lonValue = lon.toString();
        const url = new URL('https://www.7timer.info/bin/astro.php');
        url.searchParams.set('lat', latValue);
        url.searchParams.set('lon', lonValue);
        url.searchParams.set('product', 'astro');
        url.searchParams.set('output', 'json');

        try {
            const response = await fetchUpstream(url, { 'User-Agent': 'ObservApp/1.0 Astronomy Forecast' });
            if (!response.ok) {
                return problem(502, `7Timer respondió ${response.status}`);
            }

            return {
                status: 200,
                body: await response.text(),
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
            };
        } catch (error) {
            context.warn(`astro-7timer-proxy: ${error.message}`);
            return problem(502, error.message);
        }
    },
});
