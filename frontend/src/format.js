// Show money like "12,500 tk"
export function money(value) {
  return `${Number(value).toLocaleString('en-IN')} tk`
}

// Today's date as "2027-01-05" in YOUR time zone (toISOString() would give the UTC date)
export function today() {
  const d = new Date()
  const pad = (n) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}`
}
