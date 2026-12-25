// Show money like "12,500 tk"
export function money(value) {
  return `${Number(value).toLocaleString('en-IN')} tk`
}
