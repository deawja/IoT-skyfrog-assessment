import { drawCamp } from './campArt'

// Change the event identity, colors and illustration here each year.
export const theme = {
  name: 'IoT Camp',
  event: 'รุ่นปี 2026',
  draw: drawCamp,
  colors: {
    page: '#101326', field: '#191d34', ink: '#faf9ff', muted: '#b2b6ce',
    line: '#464b67', accent: '#c0afff', onAccent: '#191235',
    sky: '#151744', twilight: '#6551ab', horizon: '#ff9986',
  },
}
