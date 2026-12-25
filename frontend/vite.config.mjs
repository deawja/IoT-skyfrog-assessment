export default {
  server: {
    host: '0.0.0.0',
    watch: { usePolling: true },
    proxy: { '/api': { target: 'http://api:8080', ws: true } }
  }
}
