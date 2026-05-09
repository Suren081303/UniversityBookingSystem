// Simple language selector persistence (demo)
document.addEventListener('DOMContentLoaded', function(){
  const sel = document.getElementById('languageSelect');
  if(!sel) return;
  const stored = localStorage.getItem('metaclass-lang') || 'en';
  sel.value = stored;
  sel.addEventListener('change', function(){
    localStorage.setItem('metaclass-lang', this.value);
    // In a real app you'd reload strings / call server to persist
    alert('Language set to ' + this.value + ' (demo)');
  });
});