export default {
  server: {
    host: '0.0.0.0',
    watch: { usePolling: true },
    proxy: { '/api': 'http://api:8080' }
  }
}
