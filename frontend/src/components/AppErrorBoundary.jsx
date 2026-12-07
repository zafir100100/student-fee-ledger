import { Component } from 'react';

export default class AppErrorBoundary extends Component {
  constructor(props) {
    super(props);
    this.state = { hasError: false };
  }

  static getDerivedStateFromError() {
    return { hasError: true };
  }

  componentDidCatch(error) {
    console.error('The application encountered an unexpected rendering error.', error);
  }

  render() {
    if (this.state.hasError) {
      return (
        <main className="render-error-page">
          <div className="render-error-card">
            <p className="eyebrow">APPLICATION ERROR</p>
            <h1>We could not display this page.</h1>
            <p>Reload the application. Your saved ledger records remain in the database.</p>
            <button type="button" className="btn btn-primary" onClick={() => window.location.reload()}>
              Reload application
            </button>
          </div>
        </main>
      );
    }

    return this.props.children;
  }
}
