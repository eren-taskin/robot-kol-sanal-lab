// react-plotly.js Plotly'yi 'plotly.js/dist/plotly' yolundan yükler; "PNG indir" de aynı Plotly'yi kullanır (tek kopya).
// O yolun tür bildirimi yok; türler @types/plotly.js'ten.
declare module 'plotly.js/dist/plotly' {
  import * as Plotly from 'plotly.js'
  export default Plotly
}
